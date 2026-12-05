using eventsynс.Application.Access;
using eventsynс.Application.Interfaces.Storage;
using eventsynс.Domain.Repositories.Interfaces;

namespace eventsynс.Application.Services.Events;

public sealed class ImageService(IEventRepository eventRepository, IEventImageStorage imageStorage)
{
    public async Task<string> AddEventImageAsync(Guid eventId, string imageData, Guid currentUserId)
    {
        var eventDetails = await eventRepository.GetEventByIdAsync(eventId);
        EventAccess.RequireParticipant(eventDetails, currentUserId);
        var imageKey = await imageStorage.UploadCoverAsync(eventId, imageData);
        eventDetails.AddImage(imageKey);
        await eventRepository.SavedAsync();
        return imageKey;
    }

    public async Task RemoveEventImageAsync(Guid eventId, string imageKey, Guid currentUserId)
    {
        var eventDetails = await eventRepository.GetEventByIdAsync(eventId);
        EventAccess.RequireParticipant(eventDetails, currentUserId);
        eventDetails.RemoveImage(imageKey);
        await eventRepository.SavedAsync();
        await imageStorage.DeleteCoverAsync(eventId, imageKey);
    }
}
