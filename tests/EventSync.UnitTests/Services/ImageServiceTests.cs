using eventsynс.Application.Services.Events;
using eventsynс.Domain.Entities;
using EventSync.UnitTests.TestSupport;
using Xunit;

namespace EventSync.UnitTests.Services;

public class ImageServiceTests
{
    private readonly User organizer = TestData.CreateUser(1);
    private readonly User participant = TestData.CreateUser(2);
    private readonly Event meetup;
    private readonly InMemoryEventRepository events;
    private readonly InMemoryEventImageStorage storage = new();
    private readonly ImageService service;

    public ImageServiceTests()
    {
        meetup = TestData.CreateEvent(organizer, participant);
        events = new InMemoryEventRepository(meetup);
        service = new ImageService(events, storage);
    }

    [Fact]
    public async Task ParticipantsCanAddAndRemoveImages()
    {
        var key = await service.AddEventImageAsync(
            meetup.Id, "data:image/jpeg;base64,/9j/2Q==", participant.Id);

        Assert.Equal(key, Assert.Single(meetup.ImageEventUrl));
        await service.RemoveEventImageAsync(meetup.Id, key, organizer.Id);

        Assert.Empty(meetup.ImageEventUrl);
        Assert.Empty(storage.Covers);
    }

    [Fact]
    public async Task UserOutsideEventCannotAddImages()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.AddEventImageAsync(meetup.Id, "data:image/jpeg;base64,/9j/2Q==", Guid.NewGuid()));

        Assert.Empty(meetup.ImageEventUrl);
        Assert.Empty(storage.Covers);
    }
}
