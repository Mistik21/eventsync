namespace eventsynс.Domain.Entities;

public class Event
{
    public Guid Id { get; }
    public string Title { get; set; }
    public string Description { get; private set; }
    public string MainImageUrl { get; private set; }
    public DateTime EventStartTime { get; private set; }
    public Location EventLocation { get; private set; } = null!;
    public CollectionStatus CollectionStatus { get; private set; }
    public int CollectedBudget { get; private set; }
    public int Budget { get; private set; }
    public IReadOnlyDictionary<Guid, int> Debts { get; private set; } = new Dictionary<Guid, int>();
    public IReadOnlyList<User> Participants { get; private set; } = new List<User>();
    public Guid Organizer { get; }
    public IReadOnlyList<Item> Items { get; private set; } = new List<Item>();
    public IReadOnlyList<Activity> Activities => activities;
    public IReadOnlyList<Car> Cars => cars;
    public string[] ImageEventUrl { get; private set; } = [];
    public IReadOnlyList<Cost> Expenses => expenses;
    internal List<MetricEntry> MetricEntries { get; } = [];
    
    private readonly List<Cost> expenses = new();
    private readonly List<Activity> activities = new();
    private readonly List<Car> cars = new();

    public Event(
        Guid id,
        string title,
        string description,
        string? mainImageUrl,
        DateTime eventStartTime,
        Location eventLocation,
        int budget,
        Guid organizer)
        : this(id, title, description, mainImageUrl, eventStartTime, budget, organizer)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(budget);
        EventLocation = eventLocation;
    }

    private Event(
        Guid id,
        string title,
        string description,
        string? mainImageUrl,
        DateTime eventStartTime,
        int budget,
        Guid organizer)
    {
        Id = id;
        Title = title;
        Description = description;
        MainImageUrl = mainImageUrl;
        EventStartTime = eventStartTime;
        Budget = budget;
        Organizer = organizer;
    }

    public void ChangeTitle(string title)
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        Title = title;
    }

    public int SpentAmount()
    {
        return Expenses.Sum(e => e.Amount);
    }

    public void ChangeDescription(string description)
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        Description = description;
    }

    public void ChangeStartTime(DateTime startTime)
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        var shift=startTime-EventStartTime;
        foreach (var activity in activities)
        {
            activity.ChangeTime(activity.АctivityStartTime+shift,activity.АctivityEndTime+shift);
        }
        EventStartTime = startTime;
    }

    public void ChangeLocation(Location location)
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        EventLocation = location;
    }

    public void ChangeBudget(int budget)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(budget);
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        Budget = budget;
    }

    public void ChangeMainImage(string imageUrl)
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        MainImageUrl = imageUrl;
    }

    public void OpenCollection()
    {
        if (IsOpenCollection()) throw DomainConflict.CreateException();
        CollectionStatus = CollectionStatus.Open;
        var result = new Dictionary<Guid, int>();
        var shift = 0;
        foreach (var user in Participants)
        {
            if((Budget-shift) % Participants.Count==0)
                result.Add(user.Id, Budget / Participants.Count);
            else
            {
                result.Add(user.Id, Budget / Participants.Count+1);
                shift++;
            }
                
        }

        Debts = result;
        RecordMetric(Organizer, MetricAction.CollectionOpened);
        foreach (var (userId, amount) in result.Where(debt => debt.Value > 0))
            RecordMetric(userId, MetricAction.PaymentDue);
    }

    public bool IsOpenCollection()
    {
        return CollectionStatus == CollectionStatus.Open;
    }

    public void AddImage(string imageUrl)
    {
        ImageEventUrl = [.. ImageEventUrl, imageUrl];
    }

    public void RemoveImage(string imageUrl)
    {
        var images = ImageEventUrl.Where(image => image != imageUrl).ToArray();
        if (images.Length == ImageEventUrl.Length)
            throw new KeyNotFoundException();

        ImageEventUrl = images;
    }

    public void AddParticipant(User user)
    {
        if (IsParticipant(user.Id) || IsOpenCollection()) throw DomainConflict.CreateException();
        Participants = Participants.Append(user).ToList();
    }

    public void PayDebt(Guid userId,int amount)
    {
        if (!IsOpenCollection() || amount<0 || amount>Debts[userId]) throw DomainConflict.CreateException();
        CollectedBudget += amount;
        Debts = new Dictionary<Guid, int>(Debts) { [userId] = Debts[userId]-amount };
        if (amount > 0)
        {
            RecordMetric(userId, MetricAction.PaymentMarked);
            if (Debts[userId] == 0) RecordMetric(userId, MetricAction.PaymentCompleted);
        }
    }

    internal void RecordMetric(Guid userId, MetricAction action)
    {
        MetricEntries.Add(new MetricEntry { EventId = Id, UserId = userId, Action = action });
    }

    public void RemoveParticipant(Guid userId)
    {
        if (!IsParticipant(userId) || IsOpenCollection() || IsOrganizer(userId)) 
            throw DomainConflict.CreateException();
        
        Participants = Participants.Where(user => user.Id != userId).ToList();
    }

    public bool IsParticipant(Guid userId)
    {
        return Participants.Any(x => x.Id == userId);
    }

    public void AddItem(Item item)
    {
        Items = Items.Append(item).ToList();
    }

    public void RemoveItem(Guid itemId)
    {
        Items = Items.Where(item => item.Id != itemId).ToList();
    }

    public void ValidateActivityStartTime(DateTime startTime)
    {
        if (startTime < EventStartTime)
            throw new ArgumentOutOfRangeException(nameof(startTime));
    }

    public void AddActivity(Activity activity)
    {
        ValidateActivityStartTime(activity.АctivityStartTime);
        activities.Add(activity);
    }

    public void RemoveActivity(Guid activityId)
    {
        activities.RemoveAll(activity => activity.Id == activityId);
    }

    public void AddCar(Car car)
    {
        cars.Add(car);
    }

    public void RemoveCar(Guid carId)
    {
        cars.RemoveAll(car => car.Id == carId);
    }

    public bool IsDriver(Guid userId)
    {
        return cars.Any(car => car.IsDriver(userId));
    }
    
    public bool IsPassenger(Guid userId)
    {
        return cars.Any(car => car.IsPassenger(userId));
    }

    public bool IsOrganizer(Guid userId)
    {
        return userId == Organizer;
    }

    public void AddCost(Cost cost)
    {
        if (!IsOpenCollection() || EventStartTime<=DateTime.UtcNow) throw DomainConflict.CreateException();
        expenses.Add(cost);
    }

    public void RemoveCost(Guid costId)
    {
        if (EventStartTime<=DateTime.UtcNow) throw DomainConflict.CreateException();
        expenses.RemoveAll(cost => cost.Id == costId);
    }

    public Item GetRequiredItem(Guid itemId)
    {
        return Items.SingleOrDefault(item => item.Id == itemId) ?? throw new KeyNotFoundException();
    }
    public Cost GetRequiredCost(Guid costId)
    {
        return Expenses.SingleOrDefault(cost => cost.Id == costId) ?? throw new KeyNotFoundException();
    }
    public Activity GetRequiredActivity(Guid activityId)
    {
        return Activities.SingleOrDefault(activity => activity.Id == activityId) ?? throw new KeyNotFoundException();
    }

    public Car GetRequiredCar(Guid carId)
    {
        return Cars.SingleOrDefault(car => car.Id == carId) ?? throw new KeyNotFoundException();
    }

    public void AddSupplementalDebts()
    {
        var shortfall =Budget - SpentAmount();
        if (!IsOpenCollection() || DateTime.UtcNow < EventStartTime || shortfall >= 0)
            throw DomainConflict.CreateException();

        var share = Math.Abs(shortfall) / Debts.Count;
        var remainder = Math.Abs(shortfall) % Debts.Count;
        var updatedDebts = new Dictionary<Guid, int>(Debts.Count);

        foreach (var (userId, debt) in Debts)
        {
            var extraRuble = updatedDebts.Count < remainder ? 1 : 0;
            updatedDebts.Add(userId, debt + share + extraRuble);
        }

        Debts = updatedDebts;
        Budget = SpentAmount();
    }
}
