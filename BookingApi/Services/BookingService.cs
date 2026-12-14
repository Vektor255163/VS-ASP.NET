using BookingApi.Data;
using BookingApi.Dtos;
using BookingApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingApi.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly BookingOptions _options;

    public BookingService(AppDbContext db, IOptions<BookingOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<RoomDto>> GetRoomsAsync(CancellationToken ct)
    {
        return await _db.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .Select(r => new RoomDto(r.Id, r.Name, r.Capacity))
            .ToListAsync(ct);
    }

    public Task<bool> RoomExistsAsync(int roomId, CancellationToken ct)
        => _db.Rooms.AnyAsync(r => r.Id == roomId, ct);

    public async Task<IReadOnlyList<BookingDto>> GetRoomBookingsAsync(
        int roomId, DateOnly date, CancellationToken ct)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // Полуоткрытые интервалы: бронь попадает в день, если пересекается с [dayStart, dayEnd)
        return await _db.Bookings
            .AsNoTracking()
            .Where(b => b.RoomId == roomId && b.Start < dayEnd && b.End > dayStart)
            .OrderBy(b => b.Start)
            .Select(b => new BookingDto(b.Id, b.RoomId, b.EmployeeName, b.Start, b.End))
            .ToListAsync(ct);
    }

    public async Task<CreateBookingResult> CreateBookingAsync(
        int roomId, CreateBookingRequest request, CancellationToken ct)
    {
        // 1. Комната существует?
        var roomExists = await _db.Rooms.AnyAsync(r => r.Id == roomId, ct);
        if (!roomExists)
            return new CreateBookingResult(CreateBookingStatus.RoomNotFound);

        // 2. Окончание позже начала
        if (request.End <= request.Start)
            return new CreateBookingResult(CreateBookingStatus.ValidationError,
                Error: "Время окончания должно быть позже времени начала.");

        // 3. Длительность не больше лимита
        var duration = request.End - request.Start;
        if (duration.TotalMinutes > _options.MaxDurationMinutes)
            return new CreateBookingResult(CreateBookingStatus.ValidationError,
                Error: $"Длительность брони не должна превышать {_options.MaxDurationMinutes} минут.");

        // 4. Пересечение с существующими бронями (полуоткрытые интервалы)
        var hasOverlap = await _db.Bookings.AnyAsync(b =>
            b.RoomId == roomId &&
            b.Start < request.End &&
            request.Start < b.End, ct);
        if (hasOverlap)
            return new CreateBookingResult(CreateBookingStatus.ValidationError,
                Error: "Бронь пересекается с существующей бронью этой комнаты.");

        // 5. Сохранение
        var booking = new Booking
        {
            RoomId = roomId,
            EmployeeName = request.EmployeeName,
            Start = request.Start,
            End = request.End
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);

        var dto = new BookingDto(
            booking.Id, booking.RoomId, booking.EmployeeName,
            booking.Start, booking.End);

        return new CreateBookingResult(CreateBookingStatus.Success, dto);
    }
}