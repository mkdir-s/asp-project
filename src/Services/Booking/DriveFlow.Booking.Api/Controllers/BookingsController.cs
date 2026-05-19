using System.Security.Claims;
using DriveFlow.Booking.Application.Models;
using DriveFlow.Booking.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriveFlow.Booking.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Creates a booking request and publishes an event for fleet reservation.
    /// </summary>
    /// <param name="request">Booking dates and car id.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created pending booking.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<BookingDto>> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookingService.CreateAsync(
                new CreateBookingCommand(CurrentUserId(), request.CarId, request.PickupDate, request.ReturnDate),
                cancellationToken);
            return AcceptedAtAction(nameof(GetById), new { id = booking.Id }, booking);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    /// <summary>
    /// Returns bookings. Admins see all bookings; regular users see only their own.
    /// </summary>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>A collection of bookings.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyCollection<BookingDto>>> GetBookings(CancellationToken cancellationToken)
    {
        var bookings = User.IsInRole("Admin")
            ? await _bookingService.GetAllAsync(cancellationToken)
            : await _bookingService.GetForUserAsync(CurrentUserId(), cancellationToken);

        return Ok(bookings);
    }

    /// <summary>
    /// Returns a booking by id with user ownership checks.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The requested booking.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookingService.GetByIdAsync(id, CurrentUserId(), User.IsInRole("Admin"), cancellationToken);
            return booking is null ? NotFound() : Ok(booking);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Cancels a booking and publishes an event to release the fleet reservation.
    /// </summary>
    /// <param name="id">Booking identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The cancelled booking.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> Cancel(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookingService.CancelAsync(id, CurrentUserId(), User.IsInRole("Admin"), cancellationToken);
            return booking is null ? NotFound() : Ok(booking);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId))
        {
            throw new InvalidOperationException("JWT token does not contain a valid user id.");
        }

        return userId;
    }
}
