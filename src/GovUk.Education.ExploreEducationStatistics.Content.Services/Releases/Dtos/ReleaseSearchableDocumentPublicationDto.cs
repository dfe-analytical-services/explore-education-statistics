namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;

public record ReleaseSearchableDocumentPublicationDto
{
    public required Guid PublicationId { get; init; }

    public required string PublicationSlug { get; init; }

    public required Guid LatestReleaseId { get; init; }

    public required string LatestReleaseSlug { get; init; }
}
