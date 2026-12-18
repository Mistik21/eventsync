using eventsynс.Application.Interfaces.Events;
using eventsynс.Application.Interfaces.Storage;
using eventsynс.UI.Auth.Extensions;
using eventsynс.UI.DTOs.Requests.Images;
using eventsynс.UI.DTOs.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eventsynс.UI.Controllers;

[Authorize]
[ApiController]
[Route("api/events/{eventId:guid}/images")]
public sealed class ImagesController : ControllerBase
{
    private readonly IImageService imageService;
    private readonly IEventImageStorage imageStorage;

    public ImagesController(IImageService imageService, IEventImageStorage imageStorage)
    {
        this.imageService = imageService;
        this.imageStorage = imageStorage;
    }

    [HttpPost]
    public async Task<IActionResult> AddImage(Guid eventId, AddImageRequest request)
    {
        var currentUserId = User.GetCurrentUserId();
        var imageKey = await imageService.AddEventImageAsync(eventId, request.ImageData, currentUserId);
        var imageUrl = imageStorage.GetCoverUrl(eventId, imageKey)
            ?? throw new InvalidOperationException("The uploaded image key is invalid.");
        return Ok(new EventImageResponse(imageKey, imageUrl));
    }

    [HttpDelete]
    public async Task<IActionResult> RemoveImage(Guid eventId, RemoveImageRequest request)
    {
        var currentUserId = User.GetCurrentUserId();
        await imageService.RemoveEventImageAsync(eventId, request.ImageKey, currentUserId);
        return NoContent();
    }
}
