using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VehicleRentalSystem.Models;

namespace VehicleRentalSystem.Data;

public class AppDbContext : IdentityDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.HasIndex(v => v.PlateNumber).IsUnique();
            entity.Property(v => v.VehicleType).HasConversion<string>();
            entity.Property(v => v.Status).HasConversion<string>();
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasIndex(c => c.DriverLicenseNo).IsUnique();
            entity.HasIndex(c => c.Phone);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasIndex(b => b.BookingCode).IsUnique();
            entity.Property(b => b.Status).HasConversion<string>();
            entity.Property(b => b.PaymentStatus).HasConversion<string>();
        });
    }
}