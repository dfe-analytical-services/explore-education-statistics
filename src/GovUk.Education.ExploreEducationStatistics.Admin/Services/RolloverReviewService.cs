#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverReviewService(ContentDbContext context) : IRolloverReviewService
{
    public async Task CreateReviewItemsIfNotExist(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        IReadOnlyCollection<ItemIdAndSourceId> items
    )
    {
        if (items.Count == 0)
        {
            return;
        }

        var itemIds = items.Select(item => item.ItemId).ToList();

        var existingItemIds = await Query(releaseVersionId, itemType)
            .Where(item => itemIds.Contains(item.ItemId))
            .Select(item => item.ItemId)
            .ToHashSetAsync();

        var newReviewItems = items
            .Where(item => !existingItemIds.Contains(item.ItemId))
            .Select(item => new RolloverReviewItem
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = releaseVersionId,
                ItemType = itemType,
                ItemId = item.ItemId,
                SourceItemId = item.SourceItemId,
                Status = RolloverReviewStatus.NeedsReview,
            });

        context.RolloverReviewItems.AddRange(newReviewItems);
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

    public async Task RemoveReviewItems(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        IReadOnlyCollection<Guid> itemIds
    )
    {
        if (itemIds.Count == 0)
        {
            return;
        }

        // Called unconditionally from ordinary delete methods, so most items never had a review item.
        var reviewItems = await Query(releaseVersionId, itemType)
            .Where(item => itemIds.Contains(item.ItemId))
            .ToListAsync();

        context.RolloverReviewItems.RemoveRange(reviewItems);
        await context.SaveChangesAsync();
    }

    public Task<List<RolloverReviewItem>> List(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        Query(releaseVersionId, itemType).ToListAsync();

    public Task<int> Count(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        Query(releaseVersionId, itemType).CountAsync();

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
        var reviewItem =
            await Query(releaseVersionId, itemType).SingleOrDefaultAsync(item => item.ItemId == itemId)
            ?? throw new InvalidOperationException(
                $"No {itemType} rollover review item {itemId} exists for release version {releaseVersionId}."
            );

        reviewItem.Status = status;
        await context.SaveChangesAsync();
    }

    private IQueryable<RolloverReviewItem> Query(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        context.RolloverReviewItems.Where(item =>
            item.ReleaseVersionId == releaseVersionId && item.ItemType == itemType
        );

    private IQueryable<RolloverReviewItem> QueryNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType) =>
        Query(releaseVersionId, itemType).Where(item => item.Status == RolloverReviewStatus.NeedsReview);
}
