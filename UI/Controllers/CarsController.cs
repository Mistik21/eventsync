using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Models.Car;
using eventsynс.Domain.Entities;
using eventsynс.UI.Auth;
using eventsynс.UI.DTOs.Requests.Cars;
using eventsynс.UI.DTOs.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eventsynс.UI.Controllers;

[Authorize]
[ApiController]
[Route("api/events/{eventId:guid}/cars")]
public class CarsController : ControllerBase
{
    private readonly ICarService carService;

    public CarsController(ICarService carService)
    {
        this.carService = carService;
    }
    
    [HttpGet]
    public async Task<IActionResult> GetCars(Guid eventId)
    {
        var currentUserId = User.GetCurrentUserId();
        
        var result = await carService.GetCarsAsync(eventId, currentUserId);
        return Ok(result.Select(car => new
        {
            car.Id,
            car.Driver,
            car.MaxNumberSeats,
            car.Description,
            car.DepartureTime,
            LocationEnd = new LocationResponse(car.LocationEnd.Address, car.LocationEnd.Coordinates),
            Passengers = car.Passengers.Select(user => new { user.Id, user.Name }),
            car.OccupiedSeats,
            car.AvailableSeats,
            IsDriver = car.IsDriver(currentUserId),
            IsPassenger = car.IsPassenger(currentUserId)
        }));
    }

    [HttpGet("{carId:guid}")]
    public async Task<IActionResult> GetCar(Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();
        
        var car = await carService.GetCarAsync(eventId, carId, currentUserId);
        return Ok(new
        {
            car.Id,
            car.Driver,
            car.MaxNumberSeats,
            car.Description,
            car.DepartureTime,
            LocationEnd = new LocationResponse(car.LocationEnd.Address, car.LocationEnd.Coordinates),
            Passengers = car.Passengers.Select(user => new { user.Id, user.Name }),
            car.OccupiedSeats,
            car.AvailableSeats,
            IsDriver = car.IsDriver(currentUserId),
            IsPassenger = car.IsPassenger(currentUserId)
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateCar(CreateCarRequest data, Guid eventId)
    {
        var currentUserId = User.GetCurrentUserId();
        await carService.CreateCarAsync(
            eventId,
            new CarCreationModel(
                data.Description,
                data.MaxNumberSeats,
                data.DepartureTime,
                new Location(
                    data.LocationEnd.Address,
                    data.LocationEnd.Coordinates)
                ), currentUserId);
        return Ok();
    }

    [HttpPatch("{carId:guid}")]
    public async Task<IActionResult> UpdateCar(UpdateCarRequest data, Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();
        await carService.UpdateCarAsync(
            eventId,
            carId,
            new CarUpdateModel(
                data.Description,
                data.MaxNumberSeats,
                data.DepartureTime,
                new Location(
                    data.LocationEnd.Address,
                    data.LocationEnd.Coordinates)
            ),
            currentUserId);
        return Ok();
    }

    [HttpDelete("{carId:guid}")]
    public async Task<IActionResult> DeleteCar(Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();

        await carService.DeleteCarAsync(eventId, carId, currentUserId);
        return Ok();
    }

    [HttpPost("{carId:guid}/join")]
    public async Task<IActionResult> JoinCar(Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();
        
        await carService.JoinCarAsync(eventId, carId, currentUserId);
        return Ok();
    }

    [HttpPost("{carId:guid}/leave")]
    public async Task<IActionResult> LeaveCar(Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();
        
        await carService.LeaveCarAsync(eventId, carId, currentUserId);
        return Ok();
    }
}