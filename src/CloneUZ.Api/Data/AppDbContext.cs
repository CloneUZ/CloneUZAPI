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
    

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrainRun>(trainRun =>
        {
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
        });
    }
}