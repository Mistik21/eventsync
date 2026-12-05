using eventsynс.Application.Interfaces.Storage;
using eventsynс.Application.Services.Events;
using eventsynс.UI.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eventsynс.UI.Controllers;

[Authorize]
[ApiController]
[Route("api/events/{eventId:guid}/images")]
public sealed class ImagesController(
    ImageService imageService,
    IEventImageStorage imageStorage) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> AddImage(Guid eventId, AddImageRequest request)
    {
        var currentUserId = User.GetCurrentUserId();
        var imageKey = await imageService.AddEventImageAsync(eventId, request.ImageData, currentUserId);
        return Ok(new { ImageKey = imageKey, ImageUrl = imageStorage.GetCoverUrl(eventId, imageKey) });
    }

    [HttpDelete]
    public async Task<IActionResult> RemoveImage(Guid eventId, RemoveImageRequest request)
    {
        var currentUserId = User.GetCurrentUserId();
        await imageService.RemoveEventImageAsync(eventId, request.ImageKey, currentUserId);
        return NoContent();
    }
}

public sealed record AddImageRequest(string ImageData);
public sealed record RemoveImageRequest(string ImageKey);
