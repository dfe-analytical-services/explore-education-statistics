#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverReviewService(ContentDbContext context) : IRolloverReviewService
{
    public async Task FlagForReview(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        Guid itemId,
        Guid? sourceItemId = null
    )
    {
        if (await Find(releaseVersionId, itemType, itemId) is not null)
        {
            return;
        }

        context.RolloverReviewItems.Add(
            new RolloverReviewItem
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = releaseVersionId,
                ItemType = itemType,
                ItemId = itemId,
                SourceItemId = sourceItemId,
                Status = RolloverReviewStatus.NeedsReview,
                Created = DateTime.UtcNow,
            }
        );

        await context.SaveChangesAsync();
    }

    public Task ConfirmMapping(Guid releaseVersionId, Guid fileId) =>
        SetStatus(releaseVersionId, RolloverReviewItemType.DataFile, fileId, RolloverReviewStatus.MappingConfirmed);

    public Task RecordValidation(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId, bool hasChanges)
    {
        if (itemType is not (RolloverReviewItemType.DataBlock or RolloverReviewItemType.Footnote))
        {
            throw new ArgumentException($"Only data blocks and footnotes are validated, not a {itemType}.");
        }

        return SetStatus(
            releaseVersionId,
            itemType,
            itemId,
            hasChanges ? RolloverReviewStatus.ValidatedWithChanges : RolloverReviewStatus.ValidatedUnchanged
        );
    }

    public Task ResetToNeedsReview(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId) =>
        SetStatus(releaseVersionId, itemType, itemId, RolloverReviewStatus.NeedsReview);

    public async Task RemoveReviewItem(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId)
    {
        var item = await Find(releaseVersionId, itemType, itemId);

        // Called unconditionally from ordinary delete methods, so most items were never flagged.
        if (item is null)
        {
            return;
        }

        context.RolloverReviewItems.Remove(item);
        await context.SaveChangesAsync();
    }

    public Task<List<RolloverReviewItem>> ListNotGraduated(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        QueryNotGraduated(releaseVersionId, itemType).ToListAsync();

    public Task<int> CountNotGraduated(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        QueryNotGraduated(releaseVersionId, itemType).CountAsync();

    public Task<List<RolloverReviewItem>> ListNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        QueryNeedingReview(releaseVersionId, itemType).ToListAsync();

    public Task<int> CountNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        QueryNeedingReview(releaseVersionId, itemType).CountAsync();

    private async Task SetStatus(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        Guid itemId,
        RolloverReviewStatus status
    )
    {
        var item =
            await Find(releaseVersionId, itemType, itemId)
            ?? throw new InvalidOperationException(
                $"No {itemType} rollover review item {itemId} exists for release version {releaseVersionId}."
            );

        item.Status = status;
        await context.SaveChangesAsync();
    }

    private Task<RolloverReviewItem?> Find(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId) =>
        QueryNotGraduated(releaseVersionId, itemType).SingleOrDefaultAsync(item => item.ItemId == itemId);

    private IQueryable<RolloverReviewItem> QueryNotGraduated(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        context.RolloverReviewItems.Where(item =>
            item.ReleaseVersionId == releaseVersionId && item.ItemType == itemType
        );

    private IQueryable<RolloverReviewItem> QueryNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        QueryNotGraduated(releaseVersionId, itemType).Where(item => item.Status == RolloverReviewStatus.NeedsReview);
}
