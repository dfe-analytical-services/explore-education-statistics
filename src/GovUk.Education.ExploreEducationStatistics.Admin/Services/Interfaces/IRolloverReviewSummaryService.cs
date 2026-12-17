#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

public interface IRolloverReviewSummaryService
{
    Task<Either<ActionResult, RolloverReviewSummaryViewModel>> GetSummary(Guid releaseVersionId);
}
