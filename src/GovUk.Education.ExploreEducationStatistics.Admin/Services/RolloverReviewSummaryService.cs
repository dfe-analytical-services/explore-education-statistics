#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverReviewSummaryService(
    IPersistenceHelper<ContentDbContext> persistenceHelper,
    IRolloverReviewService rolloverReviewService,
    IRolloverDependentsService rolloverDependentsService,
    IUserService userService
) : IRolloverReviewSummaryService
{
    public async Task<Either<ActionResult, RolloverReviewSummaryViewModel>> GetSummary(Guid releaseVersionId)
    {
        return await persistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanViewReleaseVersion)
            .OnSuccess(async _ =>
            {
                var dataFilesNeedingReview = await rolloverReviewService.CountNeedingReview(
                    releaseVersionId,
                    RolloverReviewItemType.DataFile
                );

                var dataBlockStatuses = await rolloverDependentsService.GetStatusesByDependentId(
                    releaseVersionId,
                    RolloverReviewItemType.DataBlock
                );

                var footnoteStatuses = await rolloverDependentsService.GetStatusesByDependentId(
                    releaseVersionId,
                    RolloverReviewItemType.Footnote
                );

                var dataFilesNotUpdated = await rolloverReviewService.Count(
                    releaseVersionId,
                    RolloverReviewItemType.DataFile
                );

                return new RolloverReviewSummaryViewModel
                {
                    DataFilesNeedingReview = dataFilesNeedingReview,
                    DataBlocks = SummariseDependents(dataBlockStatuses.Values),
                    Footnotes = SummariseDependents(footnoteStatuses.Values),
                    Checklist = SummariseChecklist(
                        dataFilesNotUpdated,
                        dataBlockStatuses.Values,
                        footnoteStatuses.Values
                    ),
                };
            });
    }

    private static RolloverDependentsReviewSummaryViewModel SummariseDependents(
        ICollection<RolloverItemStatusViewModel> statuses
    )
    {
        var awaitingDataFile = statuses
            .Where(status => status.Status == RolloverDependentStatus.DataFilePending)
            .ToList();

        return new RolloverDependentsReviewSummaryViewModel
        {
            AwaitingDataFile = awaitingDataFile.Count,
            DataFilesAwaited = awaitingDataFile.SelectMany(status => status.PendingDataFileIds).Distinct().Count(),
            ReadyToValidate = statuses.Count(status => status.Status == RolloverDependentStatus.ValidationRequired),
        };
    }

    private static RolloverChecklistSummaryViewModel SummariseChecklist(
        int dataFilesNotUpdated,
        ICollection<RolloverItemStatusViewModel> dataBlockStatuses,
        ICollection<RolloverItemStatusViewModel> footnoteStatuses
    ) =>
        new()
        {
            DataFilesNotUpdated = dataFilesNotUpdated,
            DataBlocksNeedingReview = dataBlockStatuses.Count(NeedsReview),
            FootnotesNeedingReview = footnoteStatuses.Count(NeedsReview),
            AllResolved = dataFilesNotUpdated == 0 && dataBlockStatuses.Count == 0 && footnoteStatuses.Count == 0,
        };

    private static bool NeedsReview(RolloverItemStatusViewModel status) =>
        status.Status is RolloverDependentStatus.DataFilePending or RolloverDependentStatus.ValidationRequired;
}
