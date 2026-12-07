using eventsynс.Domain.Entities;
using EventSync.UnitTests.TestSupport;
using Xunit;

namespace EventSync.UnitTests.Domain;

public class CarTests
{
    private readonly User driver = TestData.CreateUser(1);
    private readonly User passenger = TestData.CreateUser(2);

    private Car CreateCar() =>
        new(Guid.NewGuid(), driver.Id, 2, "",
            TestData.EventStart, new Location("Park", "56.84,60.61"));

    [Fact]
    public void AddAndRemovePassenger_UpdatesAvailableSeats()
    {
        var car = CreateCar();

        car.AddPassenger(passenger);

        Assert.Equal(1, car.AvailableSeats);
        Assert.True(car.IsPassenger(passenger.Id));

        car.RemovePassenger(passenger.Id);

        Assert.Equal(2, car.AvailableSeats);
        Assert.Empty(car.Passengers);
    }

    [Fact]
    public void AddPassenger_RejectsDriver()
    {
        var car = CreateCar();

        Assert.Throws<InvalidOperationException>(
            () => car.AddPassenger(driver));
    }

    [Fact]
    public void AddPassenger_RejectsDuplicate()
    {
        var car = CreateCar();
        car.AddPassenger(passenger);

        Assert.Throws<InvalidOperationException>(
            () => car.AddPassenger(passenger));
    }

    [Fact]
    public void AddPassenger_RejectsFullCar()
    {
        var car = CreateCar();
        car.ChangeMaxNumberSeats(1);
        car.AddPassenger(passenger);

        Assert.Throws<InvalidOperationException>(
            () => car.AddPassenger(TestData.CreateUser(3)));
    }

    [Fact]
    public void ChangeMaxNumberSeats_RejectsLimitBelowOccupiedSeats()
    {
        var car = CreateCar();
        car.AddPassenger(passenger);
        car.AddPassenger(TestData.CreateUser(3));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => car.ChangeMaxNumberSeats(1));
    }
}