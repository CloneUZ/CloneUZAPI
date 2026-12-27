using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<TripWagon> TripWagons => Set<TripWagon>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Seat>(seat =>
        {
            seat.HasKey(s => s.Id);
            seat.HasIndex(s => new { s.TripId, s.WagonNumber, s.SeatNumber }).IsUnique();
            seat.Property(s => s.Version).IsRowVersion();
            seat.HasIndex(s => s.ReservedUntil);
        });

        modelBuilder.Entity<TripWagon>(wagon =>
        {
            wagon.HasKey(w => new { w.TripId, w.Number });
        });

        modelBuilder.Entity<User>(user =>
        {
            user.HasKey(u => u.Id);
            user.HasIndex(u => u.Email).IsUnique();
            user.Property(u => u.FirstName).HasMaxLength(100);
            user.Property(u => u.LastName).HasMaxLength(100);
            user.Property(u => u.Email).HasMaxLength(255);
            user.HasIndex(u => u.GoogleId).IsUnique();
            user.Property(u => u.GoogleId).HasMaxLength(128);
        });

        modelBuilder.Entity<RefreshToken>(rt =>
        {
            rt.HasKey(x => x.Id);
            rt.HasIndex(x => x.TokenHash).IsUnique();
            rt.HasIndex(x => x.UserId);
            rt.Property(x => x.TokenHash).HasMaxLength(128);
            rt.Property(x => x.RevokedReason).HasMaxLength(200);
            rt.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
            rt.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(payment =>
        {
            payment.HasKey(p => p.Id);
            payment.HasIndex(p => p.TransactionId).IsUnique();
            payment.HasIndex(p => p.UserId);
            payment.Property(p => p.TransactionId).HasMaxLength(64);
            payment.Property(p => p.RefundTransactionId).HasMaxLength(64);
            payment.Property(p => p.Currency).HasMaxLength(10);
            payment.Property(p => p.PaymentMethod).HasMaxLength(32);
            payment.Property(p => p.MaskedCardNumber).HasMaxLength(32);
            payment.Property(p => p.Amount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<PasswordResetToken>(prt =>
        {
            prt.HasKey(x => x.Id);
            prt.HasIndex(x => x.UserId);
            prt.HasIndex(x => new { x.UserId, x.UsedAtUtc, x.RevokedAtUtc });
            prt.Property(x => x.CodeHash).HasMaxLength(128);
            prt.Property(x => x.RevokedReason).HasMaxLength(200);
            prt.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

    }
}