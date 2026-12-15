using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets;

public interface IDataSetSearchableDocumentsService
{
    /// <summary>
    /// Gets a searchable document for each data set in the latest published version of a release.
    /// </summary>
    Task<Either<ActionResult, DataSetSearchableDocumentDto[]>> GetReleaseDataSetSearchableDocuments(
        string publicationSlug,
        string releaseSlug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Gets a searchable document for each data set in the latest published versions of all of a publication's releases.
    /// </summary>
    Task<Either<ActionResult, DataSetSearchableDocumentDto[]>> GetPublicationDataSetSearchableDocuments(
        string publicationSlug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists the keys of all data set searchable documents.
    /// </summary>
    Task<DataSetSearchableDocumentKeyDto[]> GetDataSetSearchableDocumentKeys(
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists the publications which have data set searchable documents, optionally restricted to those of a theme.
    /// </summary>
    Task<DataSetSearchableDocumentPublicationDto[]> GetDataSetSearchableDocumentPublications(
        Guid? themeId = null,
        CancellationToken cancellationToken = default
    );
}
