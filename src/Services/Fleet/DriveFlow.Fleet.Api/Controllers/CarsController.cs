using DriveFlow.Fleet.Application.Models;
using DriveFlow.Fleet.Application.Services;
using DriveFlow.Fleet.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriveFlow.Fleet.Api.Controllers;

[ApiController]
[Route("api/cars")]
public sealed class CarsController : ControllerBase
{
    private readonly ICarService _carService;

    public CarsController(ICarService carService)
    {
        _carService = carService;
    }

    /// <summary>
    /// Returns cars with advanced LINQ filtering, sorting, pagination and availability checks.
    /// </summary>
    /// <param name="searchTerm">Optional search term matched against make and model.</param>
    /// <param name="category">Optional category filter.</param>
    /// <param name="location">Optional pickup location filter.</param>
    /// <param name="minDailyRate">Minimum daily rental rate.</param>
    /// <param name="maxDailyRate">Maximum daily rental rate.</param>
    /// <param name="minSeats">Minimum number of seats.</param>
    /// <param name="transmission">Optional transmission filter.</param>
    /// <param name="fuelType">Optional fuel type filter.</param>
    /// <param name="status">Optional operational status filter.</param>
    /// <param name="availableFrom">Optional first rental day for availability search.</param>
    /// <param name="availableTo">Optional return date for availability search.</param>
    /// <param name="sortBy">Sort field: make, rate, year or seats.</param>
    /// <param name="descending">Whether sorting should be descending.</param>
    /// <param name="page">Page number, starting from 1.</param>
    /// <param name="pageSize">Page size from 1 to 100.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>A paged collection of cars.</returns>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<CarDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<CarDto>>> GetCars(
        [FromQuery] string? searchTerm,
        [FromQuery] CarCategory? category,
        [FromQuery] string? location,
        [FromQuery] decimal? minDailyRate,
        [FromQuery] decimal? maxDailyRate,
        [FromQuery] int? minSeats,
        [FromQuery] TransmissionType? transmission,
        [FromQuery] FuelType? fuelType,
        [FromQuery] CarStatus? status,
        [FromQuery] DateOnly? availableFrom,
        [FromQuery] DateOnly? availableTo,
        [FromQuery] string? sortBy,
        [FromQuery] bool descending,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _carService.SearchAsync(
                new CarSearchQuery
                {
                    SearchTerm = searchTerm,
                    Category = category,
                    Location = location,
                    MinDailyRate = minDailyRate,
                    MaxDailyRate = maxDailyRate,
                    MinSeats = minSeats,
                    Transmission = transmission,
                    FuelType = fuelType,
                    Status = status,
                    AvailableFrom = availableFrom,
                    AvailableTo = availableTo,
                    SortBy = sortBy,
                    Descending = descending,
                    Page = page,
                    PageSize = pageSize
                },
                cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>
    /// Returns a single car by id.
    /// </summary>
    /// <param name="id">Car identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The requested car.</returns>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CarDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var car = await _carService.GetByIdAsync(id, cancellationToken);
        return car is null ? NotFound() : Ok(car);
    }

    /// <summary>
    /// Creates a new car in the fleet inventory. Requires the Admin role.
    /// </summary>
    /// <param name="request">Car creation payload.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The created car.</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CarDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CarDto>> Create(CreateCarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var car = await _carService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = car.Id }, car);
        }
        catch (ArgumentException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>
    /// Updates an existing car. Requires the Admin role.
    /// </summary>
    /// <param name="id">Car identifier.</param>
    /// <param name="request">Updated car data.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>The updated car.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CarDto>> Update(Guid id, UpdateCarRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var car = await _carService.UpdateAsync(id, request, cancellationToken);
            return car is null ? NotFound() : Ok(car);
        }
        catch (Exception exception) when (exception is ArgumentException or ArgumentOutOfRangeException)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>
    /// Deletes a car from the fleet inventory. Requires the Admin role.
    /// </summary>
    /// <param name="id">Car identifier.</param>
    /// <param name="cancellationToken">Request cancellation token.</param>
    /// <returns>No content when deletion succeeds.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _carService.DeleteAsync(id, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (InvalidOperationException exception)
        {
            return Problem(exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
