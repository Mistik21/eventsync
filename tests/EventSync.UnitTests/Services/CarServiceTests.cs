using eventsynс.Application.Models.Car;
using eventsynс.Application.Services.Events;
using eventsynс.Domain.Entities;
using EventSync.UnitTests.TestSupport;
using Xunit;

namespace EventSync.UnitTests.Services;

public class CarServiceTests
{
    private readonly User organizer = TestData.CreateUser(1);
    private readonly User driver = TestData.CreateUser(2);
    private readonly User passenger = TestData.CreateUser(3);

    private readonly Event meetup;
    private readonly CarService service;

    public CarServiceTests()
    {
        meetup = TestData.CreateEvent(organizer, driver, passenger);

        service = new CarService(
            new InMemoryEventRepository(meetup),
            new InMemoryUserRepository(organizer, driver, passenger));
    }

    private Car AddCar(User user)
    {
        var car = new Car(Guid.NewGuid(), user.Id, 2, "",
            TestData.EventStart, new Location("Park", "56.84,60.61"));

        meetup.AddCar(car);
        return car;
    }

    [Fact]
    public async Task CreateCar_AllowsMultipleCarsForDriver()
    {
        AddCar(driver);

        var data = new CarCreationModel("", 2,
            TestData.EventStart, new Location("Park", "56.84,60.61"));

        await service.CreateCarAsync(meetup.Id, data, driver.Id);

        Assert.Equal(2, meetup.Cars.Count);
    }

    [Fact]
    public async Task JoinCar_RejectsPassengerOfAnotherCar()
    {
        var first = AddCar(driver);
        var second = AddCar(organizer);

        await service.JoinCarAsync(meetup.Id, first.Id, passenger.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.JoinCarAsync(meetup.Id, second.Id, passenger.Id));
    }

    [Fact]
    public async Task JoinCar_RejectsDriverOfAnotherCar()
    {
        AddCar(driver);
        var car = AddCar(organizer);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.JoinCarAsync(meetup.Id, car.Id, driver.Id));
    }

    [Fact]
    public async Task CreateCar_RejectsPassenger()
    {
        var car = AddCar(driver);
        car.AddPassenger(passenger);

        var data = new CarCreationModel("", 2,
            TestData.EventStart, new Location("Park", "56.84,60.61"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateCarAsync(meetup.Id, data, passenger.Id));
    }

    [Fact]
    public async Task DeleteCar_RejectsAnotherDriver()
    {
        var car = AddCar(driver);
        AddCar(organizer);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.DeleteCarAsync(meetup.Id, car.Id, organizer.Id));

        Assert.Contains(car, meetup.Cars);
    }
}