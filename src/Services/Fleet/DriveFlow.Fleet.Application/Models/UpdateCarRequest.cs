using DriveFlow.Fleet.Domain;

namespace DriveFlow.Fleet.Application.Models;

public sealed record UpdateCarRequest(
    string Make,
    string Model,
    int Year,
    CarCategory Category,
    decimal DailyRate,
    string Location,
    int Seats,
    TransmissionType Transmission,
    FuelType FuelType,
    int Mileage,
    CarStatus Status);
