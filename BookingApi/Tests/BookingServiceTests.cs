using BookingApi.Data;
using BookingApi.Dtos;
using BookingApi.Models;
using BookingApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace BookingApi.Tests;

public class BookingServiceTests
{
    private static AppDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static BookingService NewService(AppDbContext db, int maxMinutes = 120)
        => new(db, Options.Create(new BookingOptions { MaxDurationMinutes = maxMinutes }));

    // Тест 1: успешное создание брони
    [Fact]
    public async Task CreateBooking_Valid_ReturnsSuccessAndPersists()
    {
        using var db = NewContext();
        var room = new Room { Name = "Альфа", Capacity = 4 };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        var svc = NewService(db);
        var start = new DateTime(2025, 1, 15, 10, 0, 0);
        var end = start.AddHours(1);

        var result = await svc.CreateBookingAsync(
            room.Id,
            new CreateBookingRequest("Иванов", start, end),
            CancellationToken.None);

        Assert.Equal(CreateBookingStatus.Success, result.Status);
        Assert.NotNull(result.Booking);
        Assert.Equal("Иванов", result.Booking!.EmployeeName);
        Assert.Equal(1, await db.Bookings.CountAsync());
    }

    // Тест 2: отказ по бизнес-правилу — пересечение с существующей бронью
    [Fact]
    public async Task CreateBooking_Overlap_ReturnsValidationError()
    {
        using var db = NewContext();
        var room = new Room { Name = "Альфа", Capacity = 4 };
        db.Rooms.Add(room);
        db.Bookings.Add(new Booking
        {
            Room = room,
            EmployeeName = "Петров",
            Start = new DateTime(2025, 1, 15, 10, 0, 0),
            End = new DateTime(2025, 1, 15, 11, 0, 0)
        });
        await db.SaveChangesAsync();

        var svc = NewService(db);
        var result = await svc.CreateBookingAsync(
            room.Id,
            new CreateBookingRequest("Иванов",
                new DateTime(2025, 1, 15, 10, 30, 0),
                new DateTime(2025, 1, 15, 11, 30, 0)),
            CancellationToken.None);

        Assert.Equal(CreateBookingStatus.ValidationError, result.Status);
        Assert.NotNull(result.Error);
        Assert.Equal(1, await db.Bookings.CountAsync()); // новая бронь не добавлена
    }

    // Тест 3: граничный случай — полуоткрытые интервалы (конец = начало — не пересечение)
    [Fact]
    public async Task CreateBooking_AdjacentInterval_IsNotOverlap()
    {
        using var db = NewContext();
        var room = new Room { Name = "Альфа", Capacity = 4 };
        db.Rooms.Add(room);
        db.Bookings.Add(new Booking
        {
            Room = room,
            EmployeeName = "Петров",
            Start = new DateTime(2025, 1, 15, 10, 0, 0),
            End = new DateTime(2025, 1, 15, 11, 0, 0)
        });
        await db.SaveChangesAsync();

        var svc = NewService(db);
        var result = await svc.CreateBookingAsync(
            room.Id,
            new CreateBookingRequest("Иванов",
                new DateTime(2025, 1, 15, 11, 0, 0),  // == конец предыдущей
                new DateTime(2025, 1, 15, 12, 0, 0)),
            CancellationToken.None);

        Assert.Equal(CreateBookingStatus.Success, result.Status);
        Assert.Equal(2, await db.Bookings.CountAsync());
    }
}