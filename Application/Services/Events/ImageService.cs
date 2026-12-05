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
        string imageKey = null!;
        await eventRepository.SaveEventChangesAsync(eventId, async eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            imageKey = await imageStorage.UploadCoverAsync(eventId, imageData);
            eventDetails.AddImage(imageKey);
        });
        return imageKey;
    }

    public async Task RemoveEventImageAsync(Guid eventId, string imageKey, Guid currentUserId)
    {
        await eventRepository.SaveEventChangesAsync(eventId, eventDetails =>
        {
            EventAccess.RequireParticipant(eventDetails, currentUserId);
            eventDetails.RemoveImage(imageKey);
            return Task.CompletedTask;
        });
        await imageStorage.DeleteCoverAsync(eventId, imageKey);
    }
}
