#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Controllers.DataSets;

/// <summary>
/// Provides endpoints used by the Search Docs Function App to maintain data set documents for Azure AI Search indexing.
/// </summary>
[Route("api")]
[ApiController]
public class DataSetSearchableDocumentsController(IDataSetSearchableDocumentsService dataSetSearchableDocumentsService)
    : ControllerBase
{
    /// <summary>
    /// Retrieves a searchable document representation of each data set in a published release. This is used by the
    /// Search Docs Function App to create data set documents for Azure AI Search indexing.
    /// </summary>
    [HttpGet("publications/{publicationSlug}/releases/{releaseSlug}/data-sets/searchable")]
    public async Task<ActionResult<DataSetSearchableDocumentDto[]>> GetReleaseDataSetSearchableDocuments(
        string publicationSlug,
        string releaseSlug,
        CancellationToken cancellationToken = default
    ) =>
        await dataSetSearchableDocumentsService
            .GetReleaseDataSetSearchableDocuments(publicationSlug, releaseSlug, cancellationToken)
            .HandleFailuresOrOk();

    /// <summary>
    /// Retrieves a searchable document representation of each data set in the published releases of a publication.
    /// This is used by the Search Docs Function App to create data set documents for Azure AI Search indexing.
    /// </summary>
    [HttpGet("publications/{publicationSlug}/data-sets/searchable")]
    public async Task<ActionResult<DataSetSearchableDocumentDto[]>> GetPublicationDataSetSearchableDocuments(
        string publicationSlug,
        CancellationToken cancellationToken = default
    ) =>
        await dataSetSearchableDocumentsService
            .GetPublicationDataSetSearchableDocuments(publicationSlug, cancellationToken)
            .HandleFailuresOrOk();

    /// <summary>
    /// Lists the keys of every data set searchable document. This is used by the Search Docs Function App to check
    /// which data set documents are missing or should be removed.
    /// </summary>
    [HttpGet("data-sets/searchable/keys")]
    public async Task<DataSetSearchableDocumentKeyDto[]> GetDataSetSearchableDocumentKeys(
        CancellationToken cancellationToken = default
    ) => await dataSetSearchableDocumentsService.GetDataSetSearchableDocumentKeys(cancellationToken);

    /// <summary>
    /// Lists the publications which have data set searchable documents, optionally restricted to those of a theme.
    /// This is used by the Search Docs Function App to find the data set documents to create or refresh.
    /// </summary>
    [HttpGet("data-sets/searchable/publications")]
    public async Task<DataSetSearchableDocumentPublicationDto[]> GetDataSetSearchableDocumentPublications(
        [FromQuery] Guid? themeId = null,
        CancellationToken cancellationToken = default
    ) => await dataSetSearchableDocumentsService.GetDataSetSearchableDocumentPublications(themeId, cancellationToken);
}
