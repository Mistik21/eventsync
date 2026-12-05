using eventsynс.Application.Access;
using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Interfaces.Storage;
using eventsynс.Domain.Repositories.Interfaces;

namespace eventsynс.Application.Services.Events;

public sealed class ImageService : IImageService
{
    private readonly IEventRepository eventRepository;
    private readonly IEventImageStorage imageStorage;

    public ImageService(IEventRepository eventRepository, IEventImageStorage imageStorage)
    {
        this.eventRepository = eventRepository;
        this.imageStorage = imageStorage;
    }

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
