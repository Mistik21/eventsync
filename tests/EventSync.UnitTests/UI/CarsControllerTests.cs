using System.Security.Claims;
using System.Text.Json;
using eventsynс.Application.Services.Events;
using eventsynс.Domain.Entities;
using eventsynс.UI.Controllers;
using eventsynс.UI.DTOs.Responses;
using EventSync.UnitTests.TestSupport;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace EventSync.UnitTests.UI;

public class CarsControllerTests
{
    [Fact]
    public async Task GetCarsAndGetCar_ReturnOnlyPassengersOfTheCar()
    {
        var driver = TestData.CreateUser(1, "Driver");
        var passenger = TestData.CreateUser(2, "Passenger");
        var attendee = TestData.CreateUser(3, "Other attendee");
        var meetup = TestData.CreateEvent(driver, passenger, attendee);
        var car = new Car(Guid.NewGuid(), driver.Id, 2, "", TestData.EventStart, new Location("Park", ""));
        car.AddPassenger(passenger);
        meetup.AddCar(car);

        var users = new InMemoryUserRepository(driver, passenger, attendee);
        var controller = new CarsController(new CarService(new InMemoryEventRepository(meetup), users), users)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, attendee.Id.ToString())], "test"))
                }
            }
        };

        var listResult = Assert.IsType<OkObjectResult>((await controller.GetCars(meetup.Id)).Result);
        var listItem = Assert.Single(Assert.IsType<CarResponse[]>(listResult.Value));
        var detailsResult = Assert.IsType<OkObjectResult>((await controller.GetCar(meetup.Id, car.Id)).Result);
        var details = Assert.IsType<CarResponse>(detailsResult.Value);
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var listPassenger = Assert.Single(JsonSerializer.SerializeToElement(listItem, jsonOptions).GetProperty("passengers").EnumerateArray());
        var detailsPassenger = Assert.Single(JsonSerializer.SerializeToElement(details, jsonOptions).GetProperty("passengers").EnumerateArray());

        Assert.Equal(passenger.Id, listPassenger.GetProperty("id").GetGuid());
        Assert.Equal(passenger.Name, listPassenger.GetProperty("name").GetString());
        Assert.Equal(listPassenger.GetRawText(), detailsPassenger.GetRawText());
        Assert.Equal(details.Passengers.Length, details.PassengersCount);
    }
}
