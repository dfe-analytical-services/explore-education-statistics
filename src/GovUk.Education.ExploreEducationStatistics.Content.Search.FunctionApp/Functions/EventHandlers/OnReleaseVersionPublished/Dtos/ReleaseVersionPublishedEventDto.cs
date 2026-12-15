using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseVersionPublished.Dtos;

/// <summary>
/// Payload of the event raised when a release version is published
/// (see ReleaseVersionPublishedEvent in GovUk.Education.ExploreEducationStatistics.Events).
/// The publisher sends additional fields: ReleaseVersionId, LatestPublishedReleaseVersionId and
/// PreviousLatestPublishedReleaseVersionId, which this function doesn't need, so they aren't declared here.
/// The full event including these fields is logged at debug level by EventGridEventHandler.
/// </summary>
public record ReleaseVersionPublishedEventDto
{
    /// <summary>
    /// The release id for the newly published release version
    /// </summary>
    public Guid? ReleaseId { get; init; }

    /// <summary>
    /// The release slug for the newly published release version
    /// </summary>
    public string? ReleaseSlug { get; init; }

    /// <summary>
    /// The publication id for the newly published release version
    /// </summary>
    public Guid? PublicationId { get; init; }

    /// <summary>
    /// The publication slug for the newly published release version
    /// </summary>
    public string? PublicationSlug { get; init; }

    /// <summary>
    /// The published release version might not belong to the publication's latest published release.
    /// This property contains the publication's latest published release id.
    /// </summary>
    public Guid? LatestPublishedReleaseId { get; init; }

    /// <summary>
    /// The publication's latest published release id before the release version was published.
    /// </summary>
    public Guid? PreviousLatestPublishedReleaseId { get; init; }

    /// <summary>
    /// Indicates whether the publication associated with the newly published release version is archived
    /// </summary>
    public bool? IsPublicationArchived { get; init; }

    /// <summary>
    /// Is the newly published release version for the publication's latest release?
    /// </summary>
    public bool NewlyPublishedReleaseVersionIsForLatestRelease => ReleaseId == LatestPublishedReleaseId;

    /// <summary>
    /// Does publishing this release version mean the publication has a new latest release?
    /// This will always be false if it's the first release version published for the publication.
    /// </summary>
    public bool NewlyPublishedReleaseVersionIsForNewLatestRelease =>
        NewlyPublishedReleaseVersionIsForLatestRelease
        && !PreviousLatestPublishedReleaseId.IsBlank()
        && ReleaseId != PreviousLatestPublishedReleaseId;

    /// <summary>
    /// Does the event contain the fields needed to process it?
    /// These fields are always populated when the event is raised, so an event missing any of them is malformed.
    /// </summary>
    public bool IsValid() =>
        !ReleaseId.IsBlank()
        && !string.IsNullOrEmpty(ReleaseSlug)
        && !PublicationId.IsBlank()
        && !string.IsNullOrEmpty(PublicationSlug)
        && !LatestPublishedReleaseId.IsBlank();
}
