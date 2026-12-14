namespace BookingApi.Dtos;

public record RoomDto(int Id, string Name, int Capacity);

public record BookingDto(
    int Id,
    int RoomId,
    string EmployeeName,
    DateTime Start,
    DateTime End);

public record CreateBookingRequest(
    string EmployeeName,
    DateTime Start,
    DateTime End);