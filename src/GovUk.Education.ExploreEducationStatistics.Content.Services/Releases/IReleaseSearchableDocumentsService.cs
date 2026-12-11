using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Releases;

public interface IReleaseSearchableDocumentsService
{
    Task<Either<ActionResult, ReleaseSearchableDocumentDto>> GetLatestReleaseAsSearchableDocument(
        string publicationSlug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists the publications which have a release searchable document, i.e. live publications which are not archived.
    /// </summary>
    Task<ReleaseSearchableDocumentPublicationDto[]> GetReleaseSearchableDocumentPublications(
        Guid? themeId = null,
        CancellationToken cancellationToken = default
    );
}
