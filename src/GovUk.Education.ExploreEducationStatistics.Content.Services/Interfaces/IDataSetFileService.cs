using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;

public interface IDataSetFileService
{
    Task<Either<ActionResult, DataSetFileViewModel>> GetDataSetFile(
        Guid dataSetFileId,
        CancellationToken cancellationToken
    );

    Task<ActionResult> DownloadDataSetFile(Guid dataSetFileId, CancellationToken cancellationToken);

    Task<Either<ActionResult, List<DataSetSitemapItemViewModel>>> ListSitemapItems(
        CancellationToken cancellationToken = default
    );
}
