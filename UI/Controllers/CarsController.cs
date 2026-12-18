using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Models.Car;
using eventsynс.Domain.Entities;
using eventsynс.Domain.Repositories.Interfaces;
using eventsynс.UI.Auth.Extensions;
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
    private readonly IUserRepository userRepository;

    public CarsController(ICarService carService, IUserRepository userRepository)
    {
        this.carService = carService;
        this.userRepository = userRepository;
    }
    
    [HttpGet]
    public async Task<ActionResult<CarResponse[]>> GetCars(Guid eventId)
    {
        var currentUserId = User.GetCurrentUserId();

        var cars = await carService.GetCarsAsync(eventId, currentUserId);
        var responses = new List<CarResponse>(cars.Count);
        foreach (var car in cars)
        {
            responses.Add(await ToResponseAsync(car, currentUserId));
        }

        return Ok(responses.ToArray());
    }

    [HttpGet("{carId:guid}")]
    public async Task<ActionResult<CarResponse>> GetCar(Guid eventId, Guid carId)
    {
        var currentUserId = User.GetCurrentUserId();

        var car = await carService.GetCarAsync(eventId, carId, currentUserId);
        return Ok(await ToResponseAsync(car, currentUserId));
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

    private async Task<CarResponse> ToResponseAsync(Car car, Guid currentUserId)
    {
        var driver = await userRepository.GetByIdAsync(car.Driver);

        return new CarResponse(
            car.Id,
            car.Driver,
            driver.Name,
            car.Description,
            car.MaxNumberSeats,
            car.AvailableSeats,
            new LocationResponse(car.LocationEnd.Address, car.LocationEnd.Coordinates),
            car.DepartureTime,
            car.Passengers.Count,
            car.IsPassenger(currentUserId))
        {
            Passengers = car.Passengers.Select(passenger => new { passenger.Id, passenger.Name }).ToArray()
        };
    }
}
