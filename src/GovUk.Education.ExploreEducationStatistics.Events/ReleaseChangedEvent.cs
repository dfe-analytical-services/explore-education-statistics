using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Events.EventGrid;

namespace GovUk.Education.ExploreEducationStatistics.Events;

public record ReleaseChangedEvent : IEvent
{
    public ReleaseChangedEvent(
        Guid releaseId,
        string releaseSlug,
        Guid publicationId,
        string publicationSlug,
        bool isPublicationArchived
    )
    {
        Subject = releaseId.ToString();
        Payload = new EventPayload
        {
            ReleaseSlug = releaseSlug,
            PublicationId = publicationId.ToString(),
            PublicationSlug = publicationSlug,
            IsPublicationArchived = isPublicationArchived,
        };
    }

    // Changes to this event should also increment the version accordingly.
    private const string DataVersion = "1.0";
    private const string EventType = ReleaseChangedEventTypes.ReleaseChanged;

    // Which Topic endpoint to use from the appsettings
    public static string EventTopicOptionsKey => EventTopicOptionsKeys.ReleaseChanged;

    /// <summary>
    /// The ReleaseId is the subject
    /// </summary>
    public string Subject { get; }

    /// <summary>
    /// The event payload
    /// </summary>
    public EventPayload Payload { get; }

    public record EventPayload
    {
        public required string ReleaseSlug { get; init; }
        public required string PublicationId { get; init; }
        public required string PublicationSlug { get; init; }
        public required bool IsPublicationArchived { get; init; }
    }

    public EventGridEvent ToEventGridEvent() => new(Subject, EventType, DataVersion, Payload);
}
