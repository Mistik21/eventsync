using eventsynс.Domain.Entities;
using eventsynс.Domain.Repositories.Interfaces;

namespace EventSync.UnitTests.TestSupport;

internal sealed class InMemoryUserRepository(params User[] users) : IUserRepository
{
    public List<User> Users { get; } = [.. users];
    public Dictionary<long, List<(string EventTitle, int Amount)>> DebtsByTelegramId { get; init; } = [];
    public int SaveCount { get; private set; }

    public Task<User> GetByIdAsync(Guid id) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Id == id) ?? throw new KeyNotFoundException());

    public Task<User> GetByTelegramIdAsync(long telegramId) =>
        Task.FromResult(Users.SingleOrDefault(user => user.TelegramID == telegramId) ?? throw new KeyNotFoundException());

    public List<PaymentReminder> DeliveredReminders { get; } = [];

    public Task<Dictionary<long, List<PaymentReminder>>> ListDebtorsAsync() =>
        Task.FromResult(DebtsByTelegramId.ToDictionary(pair => pair.Key,
            pair => pair.Value.Select(debt => new PaymentReminder(Guid.Empty, Guid.Empty, debt.EventTitle, debt.Amount)).ToList()));

    public Task RecordDeliveredRemindersAsync(IEnumerable<PaymentReminder> reminders, DateTime deliveredAt)
    {
        DeliveredReminders.AddRange(reminders);
        return Task.CompletedTask;
    }

    public void Add(User user) => Users.Add(user);

    public Task<int> SavedAsync()
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
