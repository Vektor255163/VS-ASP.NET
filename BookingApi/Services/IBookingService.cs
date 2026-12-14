using BookingApi.Dtos;

namespace BookingApi.Services;

public interface IBookingService
{
    Task<IReadOnlyList<RoomDto>> GetRoomsAsync(CancellationToken ct);
    Task<bool> RoomExistsAsync(int roomId, CancellationToken ct);
    Task<IReadOnlyList<BookingDto>> GetRoomBookingsAsync(
        int roomId, DateOnly date, CancellationToken ct);
    Task<CreateBookingResult> CreateBookingAsync(
        int roomId, CreateBookingRequest request, CancellationToken ct);
}

public enum CreateBookingStatus
{
    Success,
    RoomNotFound,
    ValidationError
}

public record CreateBookingResult(
    CreateBookingStatus Status,
    BookingDto? Booking = null,
    string? Error = null);