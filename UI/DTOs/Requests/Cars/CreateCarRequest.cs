namespace eventsynс.UI.DTOs.Requests.Cars;

public record CreateCarRequest(
    string Description,
    int MaxNumberSeats,
    DateTime DepartureTime,
    LocationRequest LocationEnd
);