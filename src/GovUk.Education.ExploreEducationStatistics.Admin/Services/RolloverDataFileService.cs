#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationUtils;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverDataFileService(
    ContentDbContext contentDbContext,
    IReleaseFileService releaseFileService,
    IRolloverReviewService rolloverReviewService,
    IRolloverDependentsService rolloverDependentsService,
    IUserService userService
) : IRolloverDataFileService
{
    public async Task<Either<ActionResult, Unit>> ConfirmDataFileUnchanged(Guid releaseVersionId, Guid fileId)
    {
        return await contentDbContext
            .ReleaseVersions.Include(rv => rv.Release)
            .SingleOrNotFoundAsync(rv => rv.Id == releaseVersionId)
            .OnSuccess(rv => userService.CheckCanUpdateReleaseVersion(rv))
            .OnSuccess(_ => releaseFileService.CheckFileExists(releaseVersionId, fileId, FileType.Data))
            .OnSuccessDo(f => CheckCanConfirmDataFileUnchanged(releaseVersionId, f))
            .OnSuccessVoid(async _ =>
            {
                var dataBlockIdsToGraduate =
                    await rolloverDependentsService.ListDependentIdsWhoseOnlyRolledOverDataFileIs(
                        releaseVersionId,
                        RolloverReviewItemType.DataBlock,
                        fileId
                    );

                var footnoteIdsToGraduate =
                    await rolloverDependentsService.ListDependentIdsWhoseOnlyRolledOverDataFileIs(
                        releaseVersionId,
                        RolloverReviewItemType.Footnote,
                        fileId
                    );

                await contentDbContext.RequireTransaction(async () =>
                {
                    await rolloverReviewService.RemoveReviewItems(
                        releaseVersionId,
                        RolloverReviewItemType.DataBlock,
                        dataBlockIdsToGraduate
                    );
                    await rolloverReviewService.RemoveReviewItems(
                        releaseVersionId,
                        RolloverReviewItemType.Footnote,
                        footnoteIdsToGraduate
                    );
                    await rolloverReviewService.RemoveReviewItems(
                        releaseVersionId,
                        RolloverReviewItemType.DataFile,
                        [fileId]
                    );
                });
            });
    }

    private async Task<Either<ActionResult, Unit>> CheckCanConfirmDataFileUnchanged(Guid releaseVersionId, File file)
    {
        var replacementInProgress =
            await contentDbContext.ReleaseFiles.AnyAsync(rf =>
                rf.ReleaseVersionId == releaseVersionId && rf.File.ReplacingId == file.Id
            )
            || await contentDbContext.DataSetUploads.AnyAsync(u =>
                u.ReleaseVersionId == releaseVersionId && u.ReplacingFileId == file.Id
            );

        if (replacementInProgress)
        {
            return ValidationActionResult(RolloverDataFileReplacementInProgress);
        }

        var reviewItem = await rolloverReviewService.Find(releaseVersionId, RolloverReviewItemType.DataFile, file.Id);

        if (reviewItem?.Status != RolloverReviewStatus.NeedsReview)
        {
            return ValidationActionResult(RolloverDataFileNotAwaitingReview);
        }

        return Unit.Instance;
    }
}
