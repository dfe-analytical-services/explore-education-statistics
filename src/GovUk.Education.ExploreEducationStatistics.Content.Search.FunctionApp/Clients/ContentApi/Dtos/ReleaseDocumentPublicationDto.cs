using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Domain;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Clients.ContentApi.Dtos;

public record ReleaseDocumentPublicationDto
{
    public Guid? PublicationId { get; init; }
    public string? PublicationSlug { get; init; }
    public Guid? LatestReleaseId { get; init; }
    public string? LatestReleaseSlug { get; init; }

    public ReleaseDocumentPublication ToModel() =>
        new()
        {
            PublicationId = PublicationId.ThrowIfBlank(nameof(PublicationId)),
            PublicationSlug = PublicationSlug.ThrowIfBlank(nameof(PublicationSlug)),
            LatestReleaseSlug = LatestReleaseSlug.ThrowIfBlank(nameof(LatestReleaseSlug)),
        };
}
