using Microsoft.EntityFrameworkCore;

namespace EmberOlive.Api.Data;

/// <summary>The connection between our C# classes and the SQLite database file.</summary>
public class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var reservation = modelBuilder.Entity<Reservation>();
        reservation.Property(r => r.Name).HasMaxLength(80);
        reservation.Property(r => r.Email).HasMaxLength(120);
        reservation.Property(r => r.Time).HasMaxLength(5);
        reservation.Property(r => r.Notes).HasMaxLength(500);
        // Store the status as text ("Pending") instead of a number, so the database is easy to read.
        reservation.Property(r => r.Status).HasConversion<string>();
        reservation.HasIndex(r => r.Date);
    }
}
