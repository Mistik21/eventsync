namespace eventsynс.Domain.Entities;

public class Car
{
    public Guid Id { get; }
    public Guid Driver { get; }
    public int MaxNumberSeats { get; private set; }
    public string Description { get; private set; }
    public DateTime DepartureTime { get; private set; }
    public Location LocationEnd { get; private set; } = null!;
    public IReadOnlyList<User> Passengers => passengers;
    private readonly List<User> passengers = [];
    
    public int OccupiedSeats => Passengers.Count;
    public int AvailableSeats => MaxNumberSeats - OccupiedSeats;

    public Car(
        Guid id,
        Guid driver,
        int maxNumberSeats,
        string description,
        DateTime departureTime,
        Location locationEnd) : this(id, driver, maxNumberSeats, description, departureTime)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxNumberSeats);
        LocationEnd = locationEnd;
    }

    private Car(
        Guid id,
        Guid driver,
        int maxNumberSeats,
        string description,
        DateTime departureTime)
    {
        Id = id;
        Driver = driver;
        MaxNumberSeats = maxNumberSeats;
        Description = description;
        DepartureTime = departureTime;
    }

    public void ChangeDescription(string description)
    {
        Description = description;
    }

    public void ChangeLocationEnd(Location location)
    {
        LocationEnd = location;
    }

    public void ChangeMaxNumberSeats(int maxSeats)
    {
        if (maxSeats <= 0 || maxSeats < OccupiedSeats)
            throw new ArgumentOutOfRangeException();
        
        MaxNumberSeats = maxSeats;
    }

    public void ChangeDepartureTime(DateTime departureTime)
    {
        DepartureTime = departureTime;
    }

    public void AddPassenger(User user)
    {
        if (!HasAvailableSeats() || IsPassenger(user.Id) || IsDriver(user.Id))
            throw DomainConflict.CreateException();
            
        passengers.Add(user);
    }

    public void RemovePassenger(Guid userId)
    {
        if (!IsPassenger(userId))
            throw DomainConflict.CreateException();
        
        passengers.RemoveAll(x => x.Id == userId);
    }

    public bool IsPassenger(Guid userId)
    {
        return passengers.Any(user => user.Id == userId);
    }

    public bool IsDriver(Guid userId)
    {
        return Driver == userId;
    }

    private bool HasAvailableSeats()
    {
        return AvailableSeats > 0;
    }
}