using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Controllers.Api.Releases;

[Route("api")]
[ApiController]
[Authorize]
public class RolloverReviewController(
    IRolloverReviewSummaryService rolloverReviewSummaryService,
    IRolloverDataFileService rolloverDataFileService
) : ControllerBase
{
    [HttpGet("releaseVersions/{releaseVersionId:guid}/rollover-review-summary")]
    public async Task<ActionResult<RolloverReviewSummaryViewModel>> GetRolloverReviewSummary(Guid releaseVersionId)
    {
        return await rolloverReviewSummaryService.GetSummary(releaseVersionId).HandleFailuresOrOk();
    }

    [HttpPost("releaseVersions/{releaseVersionId:guid}/data/{fileId:guid}/confirm-unchanged")]
    public async Task<ActionResult> ConfirmDataFileUnchanged(Guid releaseVersionId, Guid fileId)
    {
        return await rolloverDataFileService
            .ConfirmDataFileUnchanged(releaseVersionId, fileId)
            .HandleFailuresOrNoContent();
    }
}
