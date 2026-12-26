using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Route = CloneUZ.Api.Domain.Route;

namespace CloneUZ.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Station> Stations => Set<Station>();
    public DbSet<RouteStation> RouteStations => Set<RouteStation>();
    public DbSet<Route> Routes => Set<Route>();
    
    public DbSet<Train> Trains => Set<Train>();
    public DbSet<TrainRun> TrainRuns => Set<TrainRun>();
    
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<TripWagon> TripWagons => Set<TripWagon>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AdditionalOffers>  AdditionalOffers => Set<AdditionalOffers>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Ticket>  Tickets => Set<Ticket>();
    

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrainRun>(trainRun =>
        {
            trainRun.HasIndex(t => new
            {
                t.TrainId,
                t.RouteId
            });
            
            trainRun.HasOne(tr => tr.Train)
                .WithMany(t => t.TrainsRun)
                .HasForeignKey(tr => tr.TrainId)
                .OnDelete(DeleteBehavior.Restrict);
            
            trainRun.HasOne(tr => tr.Route)
                .WithMany(t => t.TrainRun)
                .HasForeignKey(tr => tr.RouteId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RouteStation>(routeStation =>
        {
            routeStation.HasIndex(rs => new {rs.RoutesId, rs.StationCode });
            routeStation.HasOne(rs=>rs.Routes).WithMany(r=>r.Sations)
                .HasForeignKey(rs=>rs.RoutesId).OnDelete(DeleteBehavior.Cascade);
        });
        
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
        modelBuilder.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Id).ValueGeneratedOnAdd();
            ticket.HasKey(t => t.Id);
            ticket.HasIndex(t => new { t.UserId, t.Status });
            ticket.HasIndex(t => new { t.UserId, t.Id })
                .HasFilter("\"Status\" = 'bought'");
            
            ticket.HasIndex(t => t.TrainRunId);
            
            ticket.HasIndex(t => new { t.UserId, t.Id })
                .IncludeProperties(t => new { t.From, t.To, t.Price, t.EndedDate, t.FullDuration })
                .HasFilter("\"Status\" = 'bought'");
        });
        modelBuilder.Entity<AdditionalOffers>(offer =>
        {
            offer.HasIndex(o => new { o.ChoosedBy, o.OriginOfferId });

            offer.HasIndex(o => o.Id)
                .HasFilter("\"ChoosedBy\" IS NULL AND \"OriginOfferId\" IS NULL");
        });
    }
}