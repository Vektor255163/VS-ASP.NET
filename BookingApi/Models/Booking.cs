namespace BookingApi.Models;

public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}