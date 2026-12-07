namespace eventsynс.UI.DTOs.Requests.Cars;

public record UpdateCarRequest(
    string Description,
    int MaxNumberSeats,
    DateTime DepartureTime,
    LocationRequest LocationEnd
);