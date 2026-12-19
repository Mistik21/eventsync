using eventsynс.Application.Access;
using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Models.Car;
using eventsynс.Domain;
using eventsynс.Domain.Entities;
using eventsynс.Domain.Repositories.Interfaces;

namespace eventsynс.Application.Services.Events;

public class CarService : ICarService
{
    private readonly IEventRepository eventRepository;
    private readonly IUserRepository userRepository;

    public CarService(IEventRepository eventRepository, IUserRepository userRepository)
    {
        this.eventRepository = eventRepository;
        this.userRepository = userRepository;
    }
    
    public async Task<List<Car>> GetCarsAsync(Guid eventId, Guid currentUserId)
    {
        var eventDetails = await eventRepository.GetEventByIdAsync(eventId);
        EventAccess.RequireParticipant(eventDetails, currentUserId);
        return eventDetails.Cars.ToList();
    }

    public async Task<Car> GetCarAsync(Guid eventId, Guid carId, Guid currentUserId)
    {
        var eventDetails = await eventRepository.GetEventByIdAsync(eventId);
        EventAccess.RequireParticipant(eventDetails, currentUserId);
        return eventDetails.GetRequiredCar(carId);
    }

    public async Task<Guid> CreateCarAsync(Guid eventId, CarCreationModel data, Guid currentUserId)
    {
        Car? car = null;
        await eventRepository.SaveEventChangesAsync(eventId,  eventDetails =>
        {
           EventAccess.RequireParticipant(eventDetails, currentUserId);
           if (eventDetails.IsPassenger(currentUserId))
               throw DomainConflict.CreateException();
               
           car = new Car(
                Guid.Empty,
                currentUserId,
                data.MaxNumberSeats,
                data.Description,
                data.DepartureTime,
                data.LocationEnd
            );
            eventDetails.AddCar(car);
            eventDetails.RecordMetric(currentUserId, MetricAction.RideCreated);
            return Task.CompletedTask;
        });
        return car!.Id;
    }

    public Task UpdateCarAsync(Guid eventId, Guid carId, CarUpdateModel data, Guid currentUserId)
    {
        return eventRepository.SaveEventChangesAsync(eventId, eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            var car = eventDetails.GetRequiredCar(carId);
            CarAccess.RequireDriver(car, currentUserId);
            car.ChangeMaxNumberSeats(data.MaxNumberSeats);
            car.ChangeDescription(data.Description);
            car.ChangeDepartureTime(data.DepartureTime);
            car.ChangeLocationEnd(data.LocationEnd);
            return Task.CompletedTask;
        });
    }

    public Task DeleteCarAsync(Guid eventId, Guid carId, Guid currentUserId)
    {
        return eventRepository.SaveEventChangesAsync(eventId, eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            var car = eventDetails.GetRequiredCar(carId);
            CarAccess.RequireDriver(car, currentUserId);
            eventDetails.RemoveCar(carId);
            eventRepository.RemoveCar(car);
            return Task.CompletedTask;
        });
    }

    public Task JoinCarAsync(Guid eventId, Guid carId, Guid currentUserId)
    {
        return eventRepository.SaveEventChangesAsync(eventId, async eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            var car = eventDetails.GetRequiredCar(carId);
            if (eventDetails.IsPassenger(currentUserId) || eventDetails.IsDriver(currentUserId))
                throw DomainConflict.CreateException();

            var user = await userRepository.GetByIdAsync(currentUserId);
            car.AddPassenger(user);
            eventDetails.RecordMetric(currentUserId, MetricAction.RideJoined);
        });
    }

    public Task LeaveCarAsync(Guid eventId, Guid carId, Guid currentUserId)
    {
        return eventRepository.SaveEventChangesAsync(eventId, eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            var car = eventDetails.GetRequiredCar(carId);
            car.RemovePassenger(currentUserId);
            return Task.CompletedTask;
        });
    }
}
