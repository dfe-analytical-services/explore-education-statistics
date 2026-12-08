#nullable enable
using System.Net.Mime;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Controllers;

[ApiController]
[Route("api")]
[Produces(MediaTypeNames.Application.Json)]
public class DataSetFilesController(IDataSetFileService dataSetFileService) : ControllerBase
{
    [HttpGet("data-set-files/{dataSetFileId:guid}")]
    public async Task<ActionResult<DataSetFileViewModel>> GetDataSetFile(
        Guid dataSetFileId,
        CancellationToken cancellationToken
    )
    {
        return await dataSetFileService.GetDataSetFile(dataSetFileId, cancellationToken).HandleFailuresOrOk();
    }

    [HttpGet("data-set-files/{dataSetFileId:guid}/download")]
    public async Task<ActionResult> DownloadDataSetFile(Guid dataSetFileId, CancellationToken cancellationToken)
    {
        HttpContext.Response.Headers["X-Robots-Tag"] = "noindex";

        return await dataSetFileService.DownloadDataSetFile(dataSetFileId, cancellationToken);
    }

    [HttpGet("data-set-files/sitemap-items")]
    public async Task<ActionResult<List<DataSetSitemapItemViewModel>>> ListSitemapItems(
        CancellationToken cancellationToken = default
    ) => await dataSetFileService.ListSitemapItems(cancellationToken).HandleFailuresOrOk();
}
