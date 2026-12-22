#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Controllers.Releases;

/// <summary>
/// Provides endpoints used by the Search Docs Function App to maintain release documents for Azure AI Search indexing.
/// </summary>
[Route("api")]
[ApiController]
public class ReleaseSearchableDocumentsController(IReleaseSearchableDocumentsService releaseSearchableDocumentsService)
    : ControllerBase
{
    /// <summary>
    /// Retrieves a searchable document representation of the latest published release of a publication. This is used
    /// by the Search Docs Function App to create a release document for Azure AI Search indexing.
    /// </summary>
    [HttpGet("publications/{publicationSlug}/releases/latest/searchable")]
    public async Task<ActionResult<ReleaseSearchableDocumentDto>> GetLatestReleaseAsSearchableDocument(
        string publicationSlug,
        CancellationToken cancellationToken = default
    ) =>
        await releaseSearchableDocumentsService
            .GetLatestReleaseAsSearchableDocument(publicationSlug, cancellationToken)
            .HandleFailuresOrOk();

    /// <summary>
    /// Lists the publications which have a release searchable document, optionally restricted to those of a theme.
    /// This is used by the Search Docs Function App to find the release documents to create or refresh.
    /// </summary>
    [HttpGet("releases/searchable/publications")]
    public async Task<ReleaseSearchableDocumentPublicationDto[]> GetReleaseSearchableDocumentPublications(
        [FromQuery] Guid? themeId = null,
        CancellationToken cancellationToken = default
    ) => await releaseSearchableDocumentsService.GetReleaseSearchableDocumentPublications(themeId, cancellationToken);
}
