using Azure.Messaging.EventGrid;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;

public static class EventGridEventExtensions
{
    /// <summary>
    /// Gets the id held in the subject of an event, e.g. the theme id of a theme changed event, the publication id of a
    /// publication changed event, or the release id of a release changed event.
    /// </summary>
    /// <remarks>
    /// Throwing is deliberate. Every event raiser sets the Event Grid event subject from a Guid, so any other value
    /// means the event is malformed. Failing the message sends it to the poison queue so it can be looked at, rather
    /// than partly handling it and silently dropping some of its output.
    /// </remarks>
    /// <exception cref="FormatException">Thrown if the subject is not a valid Guid.</exception>
    public static Guid GetSubjectAsGuid(this EventGridEvent eventGridEvent) =>
        Guid.TryParse(eventGridEvent.Subject, out var id)
            ? id
            : throw new FormatException(
                $"Subject \"{eventGridEvent.Subject}\" of event {eventGridEvent.Id} of type "
                    + $"\"{eventGridEvent.EventType}\" is not a valid Guid."
            );
}
