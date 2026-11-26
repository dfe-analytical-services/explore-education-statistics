namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Domain;

/// <summary>
/// Identifies a publication which has a release document.
/// </summary>
public record ReleaseDocumentPublication
{
    public required Guid PublicationId { get; init; }
    public required string PublicationSlug { get; init; }
    public required string LatestReleaseSlug { get; init; }
}
