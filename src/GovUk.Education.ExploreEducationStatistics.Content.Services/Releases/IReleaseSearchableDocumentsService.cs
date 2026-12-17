using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Releases;

public interface IReleaseSearchableDocumentsService
{
    /// <summary>
    /// Gets a searchable document for the latest published release of a publication.
    /// </summary>
    Task<Either<ActionResult, ReleaseSearchableDocumentDto>> GetLatestReleaseAsSearchableDocument(
        string publicationSlug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists the publications which have a release searchable document, i.e. live publications which are not archived,
    /// optionally restricted to those of a theme.
    /// </summary>
    Task<ReleaseSearchableDocumentPublicationDto[]> GetReleaseSearchableDocumentPublications(
        Guid? themeId = null,
        CancellationToken cancellationToken = default
    );
}
