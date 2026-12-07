using eventsynс.Application.Models;
using eventsynс.Application.Models.Car;
using eventsynс.Domain;
using eventsynс.Domain.Entities;

namespace eventsynс.Application.Interfaces.Events;

public interface ICarService
{
    Task<List<Car>> GetCarsAsync(Guid eventId, Guid currentUserId);
    Task<Car> GetCarAsync(Guid eventId, Guid carId, Guid currentUserId);

    Task<Guid> CreateCarAsync(Guid eventId, CarCreationModel data, Guid currentUserId);

    Task UpdateCarAsync(Guid eventId, Guid carId, CarUpdateModel data, Guid currentUserId);

    Task DeleteCarAsync(Guid eventId, Guid carId, Guid currentUserId);

    Task JoinCarAsync(Guid eventId, Guid carId, Guid currentUserId);
    Task LeaveCarAsync(Guid eventId, Guid carId, Guid currentUserId);
}