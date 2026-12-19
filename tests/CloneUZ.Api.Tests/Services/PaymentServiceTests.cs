using CloneUZ.Api.Contracts.Payment;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Realtime;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CloneUZ.Api.Tests.Services;

public sealed class PaymentServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 19, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _db;
    private readonly Mock<ISeatLockService> _locksMock;
    private readonly Mock<ISeatMapNotifier> _notifierMock;
    private readonly FakeTimeProvider _clock;
    private readonly PaymentService _sut;

    public PaymentServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _locksMock = new Mock<ISeatLockService>();
        _notifierMock = new Mock<ISeatMapNotifier>();
        _clock = new FakeTimeProvider(Now);

        _sut = new PaymentService(
            _db,
            _locksMock.Object,
            _notifierMock.Object,
            _clock,
            NullLogger<PaymentService>.Instance);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task ProcessPaymentAsync_ValidReservedSeats_CreatesPaymentMarksSeatsSoldAndNotifies()
    {
        var userId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        var seat5 = new Seat(tripId, 2, 5);
        var seat6 = new Seat(tripId, 2, 6);
        seat5.Reserve(userId, Now, TimeSpan.FromMinutes(15));
        seat6.Reserve(userId, Now, TimeSpan.FromMinutes(15));

        _db.Seats.AddRange(seat5, seat6);
        await _db.SaveChangesAsync();

        var request = new ProcessPaymentRequest(
            TripId: tripId,
            WagonNumber: 2,
            Seats: [6, 5],
            Amount: 640.50m,
            CardNumber: "4149 4991 1234 5678");

        var (response, error, statusCode) = await _sut.ProcessPaymentAsync(userId, request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Null(error);
        Assert.NotNull(response);
        Assert.Equal("Succeeded", response.Status);
        Assert.StartsWith("TXN-UZ-", response.TransactionId);
        Assert.Equal("**** **** **** 5678", response.MaskedCardNumber);
        Assert.Equal([5, 6], response.Seats);

        var savedPayment = await _db.Payments.SingleAsync();
        Assert.Equal(userId, savedPayment.UserId);
        Assert.Equal(640.50m, savedPayment.Amount);
        Assert.Equal(PaymentStatus.Succeeded, savedPayment.Status);

        var updatedSeats = await _db.Seats.OrderBy(s => s.SeatNumber).ToListAsync();
        Assert.All(updatedSeats, s =>
        {
            Assert.Equal(SeatStatus.Sold, s.Status);
            Assert.Equal(userId, s.ReservedBy);
            Assert.Null(s.ReservedUntil);
        });

        _locksMock.Verify(
            l => l.ReleaseAsync(tripId, 2, It.Is<IReadOnlyList<int>>(arr => arr.SequenceEqual(new[] { 5, 6 })), userId),
            Times.Once);
        _notifierMock.Verify(
            n => n.SeatsChangedAsync(tripId, 2, It.Is<IReadOnlyList<int>>(arr => arr.SequenceEqual(new[] { 5, 6 })), SeatStatus.Sold),
            Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ExpiredReservation_Returns409ConflictAndDoesNotCreatePayment()
    {
        var userId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        var seat = new Seat(tripId, 1, 10);
        seat.Reserve(userId, Now.AddMinutes(-20), TimeSpan.FromMinutes(15));

        _db.Seats.Add(seat);
        await _db.SaveChangesAsync();

        var request = new ProcessPaymentRequest(tripId, 1, [10], 300m, "4149499112345678");

        var (response, error, statusCode) = await _sut.ProcessPaymentAsync(userId, request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Null(response);
        Assert.NotNull(error);
        Assert.Empty(await _db.Payments.ToListAsync());
    }

    [Fact]
    public async Task ProcessPaymentAsync_ReservedByAnotherUser_Returns409Conflict()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        var seat = new Seat(tripId, 1, 3);
        seat.Reserve(ownerId, Now, TimeSpan.FromMinutes(15));

        _db.Seats.Add(seat);
        await _db.SaveChangesAsync();

        var request = new ProcessPaymentRequest(tripId, 1, [3], 250m, "4149499112345678");

        var (response, error, statusCode) = await _sut.ProcessPaymentAsync(otherUserId, request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Null(response);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task ProcessPaymentAsync_InvalidCardOrAmount_Returns400BadRequest()
    {
        var request = new ProcessPaymentRequest(Guid.NewGuid(), 1, [1], -50m, "123");

        var (response, error, statusCode) = await _sut.ProcessPaymentAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Null(response);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task RefundPaymentAsync_SucceededPayment_RefundsReleasesSeatsAndNotifies()
    {
        var userId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        var seat = new Seat(tripId, 3, 12);
        seat.Reserve(userId, Now, TimeSpan.FromMinutes(15));
        seat.Sell(userId, Now);

        _db.Seats.Add(seat);
        _db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(),
            TransactionId = "TXN-UZ-AABB1122",
            UserId = userId,
            TripId = tripId,
            WagonNumber = 3,
            SeatNumbers = [12],
            Amount = 420m,
            MaskedCardNumber = "**** **** **** 1111",
            Status = PaymentStatus.Succeeded,
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        _clock.Advance(TimeSpan.FromMinutes(5));

        var (response, error, statusCode) = await _sut.RefundPaymentAsync(
            userId,
            new RefundPaymentRequest("txn-uz-aabb1122", "Зміна планів"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Null(error);
        Assert.NotNull(response);
        Assert.Equal("Refunded", response.Status);
        Assert.StartsWith("REF-UZ-", response.RefundTransactionId);

        var updatedPayment = await _db.Payments.SingleAsync();
        Assert.Equal(PaymentStatus.Refunded, updatedPayment.Status);
        Assert.NotNull(updatedPayment.RefundedAtUtc);

        var releasedSeat = await _db.Seats.SingleAsync();
        Assert.Equal(SeatStatus.Available, releasedSeat.Status);
        Assert.Null(releasedSeat.ReservedBy);

        _notifierMock.Verify(
            n => n.SeatsChangedAsync(tripId, 3, It.Is<IReadOnlyList<int>>(arr => arr.SequenceEqual(new[] { 12 })), SeatStatus.Available),
            Times.Once);
    }

    [Fact]
    public async Task RefundPaymentAsync_AlreadyRefunded_Returns409Conflict()
    {
        var userId = Guid.NewGuid();
        _db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(),
            TransactionId = "TXN-UZ-REFUNDED",
            UserId = userId,
            TripId = Guid.NewGuid(),
            WagonNumber = 1,
            SeatNumbers = [1],
            Amount = 200m,
            MaskedCardNumber = "**** **** **** 2222",
            Status = PaymentStatus.Refunded,
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, error, statusCode) = await _sut.RefundPaymentAsync(
            userId,
            new RefundPaymentRequest("TXN-UZ-REFUNDED"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Null(response);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task GetUserPaymentsAsync_ReturnsOnlyUserPaymentsNewestFirst()
    {
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        _db.Payments.AddRange(
            new Payment
            {
                Id = Guid.NewGuid(),
                TransactionId = "TXN-OLD",
                UserId = userId,
                TripId = Guid.NewGuid(),
                WagonNumber = 1,
                SeatNumbers = [1],
                Amount = 100m,
                MaskedCardNumber = "**** **** **** 1111",
                CreatedAtUtc = Now.UtcDateTime.AddHours(-2)
            },
            new Payment
            {
                Id = Guid.NewGuid(),
                TransactionId = "TXN-NEW",
                UserId = userId,
                TripId = Guid.NewGuid(),
                WagonNumber = 1,
                SeatNumbers = [2],
                Amount = 200m,
                MaskedCardNumber = "**** **** **** 1111",
                CreatedAtUtc = Now.UtcDateTime
            },
            new Payment
            {
                Id = Guid.NewGuid(),
                TransactionId = "TXN-OTHER",
                UserId = otherUserId,
                TripId = Guid.NewGuid(),
                WagonNumber = 1,
                SeatNumbers = [3],
                Amount = 300m,
                MaskedCardNumber = "**** **** **** 9999",
                CreatedAtUtc = Now.UtcDateTime
            });
        await _db.SaveChangesAsync();

        var list = await _sut.GetUserPaymentsAsync(userId, CancellationToken.None);

        Assert.Equal(2, list.Count);
        Assert.Equal("TXN-NEW", list[0].TransactionId);
        Assert.Equal("TXN-OLD", list[1].TransactionId);
    }
}