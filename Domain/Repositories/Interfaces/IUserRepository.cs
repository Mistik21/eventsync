using eventsynс.Domain.Entities;

namespace eventsynс.Domain.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User> GetByIdAsync(Guid id);
    Task<User> GetByTelegramIdAsync(long telegramId);
    Task<Dictionary<long, List<PaymentReminder>>> ListDebtorsAsync();
    Task RecordDeliveredRemindersAsync(IEnumerable<PaymentReminder> reminders, DateTime deliveredAt);
    Task<int> SavedAsync();
    void Add(User user);
}

public sealed record PaymentReminder(Guid EventId, Guid UserId, string EventTitle, int Amount);
