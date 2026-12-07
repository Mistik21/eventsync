namespace eventsynс.UI.DTOs.Responses;

public record class CarResponse(
    Guid Id,
    Guid DriverId,
    string DriverName,
    string Description,
    int MaxNumberSeats,
    int AvailableSeats,
    LocationResponse LocationEnd,
    DateTime DepartureTime,
    int PassengersCount,
    bool IsPassenger
)
{
    public object[] Passengers { get; init; } = [];
}
