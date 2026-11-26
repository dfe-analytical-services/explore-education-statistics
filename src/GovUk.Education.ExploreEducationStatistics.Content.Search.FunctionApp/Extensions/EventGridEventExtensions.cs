using Azure.Messaging.EventGrid;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;

public static class EventGridEventExtensions
{
    /// <summary>
    /// Gets the id held in the subject of an event, e.g. the theme id of a theme event, the publication id of a
    /// publication event, or the release id of a release slug changed event.
    /// </summary>
    /// <exception cref="FormatException">Thrown if the subject is not a valid Guid.</exception>
    public static Guid GetSubjectAsGuid(this EventGridEvent eventGridEvent) =>
        Guid.TryParse(eventGridEvent.Subject, out var id)
            ? id
            : throw new FormatException(
                $"Subject \"{eventGridEvent.Subject}\" of event {eventGridEvent.Id} of type "
                    + $"\"{eventGridEvent.EventType}\" is not a valid Guid."
            );

    /// <summary>
    /// Gets the id held in the subject of an event, or null if the subject is not a valid Guid.
    /// </summary>
    public static Guid? GetSubjectAsGuidOrNull(this EventGridEvent eventGridEvent) =>
        Guid.TryParse(eventGridEvent.Subject, out var id) ? id : null;
}
