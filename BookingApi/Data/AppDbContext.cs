using BookingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BookingApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Room>()
            .HasMany(r => r.Bookings)
            .WithOne(b => b.Room!)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        // Сид начальных данных
        modelBuilder.Entity<Room>().HasData(
            new Room { Id = 1, Name = "Альфа", Capacity = 4 },
            new Room { Id = 2, Name = "Бета", Capacity = 8 },
            new Room { Id = 3, Name = "Гамма", Capacity = 12 }
        );

        var seedDate = new DateTime(2025, 1, 15);
        modelBuilder.Entity<Booking>().HasData(
            new Booking { Id = 1, RoomId = 1, EmployeeName = "Иванов",
                Start = seedDate.AddHours(9), End = seedDate.AddHours(10) },
            new Booking { Id = 2, RoomId = 1, EmployeeName = "Петров",
                Start = seedDate.AddHours(11), End = seedDate.AddHours(12) },
            new Booking { Id = 3, RoomId = 2, EmployeeName = "Сидоров",
                Start = seedDate.AddHours(14), End = seedDate.AddHours(15) }
        );
    }
}