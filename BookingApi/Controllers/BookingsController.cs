using BookingApi.Dtos;
using BookingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookingApi.Controllers;

[ApiController]
[Route("api")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _service;
    public BookingsController(IBookingService service) => _service = service;

    [HttpGet("rooms")]
    [ProducesResponseType(typeof(IReadOnlyList<RoomDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoomDto>>> GetRooms(CancellationToken ct)
    {
        var rooms = await _service.GetRoomsAsync(ct);
        return Ok(rooms);
    }

    [HttpGet("rooms/{roomId:int}/bookings")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetBookings(
        int roomId, [FromQuery] DateOnly date, CancellationToken ct)
    {
        if (!await _service.RoomExistsAsync(roomId, ct))
            return NotFound();

        var bookings = await _service.GetRoomBookingsAsync(roomId, date, ct);
        return Ok(bookings);
    }

    [HttpPost("rooms/{roomId:int}/bookings")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        int roomId, [FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        var result = await _service.CreateBookingAsync(roomId, request, ct);

        return result.Status switch
        {
            CreateBookingStatus.RoomNotFound => NotFound(),
            CreateBookingStatus.ValidationError => Problem(
                title: "Некорректная бронь",
                detail: result.Error,
                statusCode: StatusCodes.Status400BadRequest),
            CreateBookingStatus.Success => CreatedAtAction(
                nameof(GetBookings),
                new
                {
                    roomId,
                    date = DateOnly.FromDateTime(result.Booking!.Start)
                },
                result.Booking),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}