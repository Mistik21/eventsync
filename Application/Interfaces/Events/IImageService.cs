namespace eventsynс.Application.Interfaces.Events;

public interface IImageService
{
    Task<string> AddEventImageAsync(Guid eventId, string imageData, Guid currentUserId);
    Task RemoveEventImageAsync(Guid eventId, string imageKey, Guid currentUserId);
}
