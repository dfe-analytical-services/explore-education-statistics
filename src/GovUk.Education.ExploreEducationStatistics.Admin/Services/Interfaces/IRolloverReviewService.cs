#nullable enable
using GovUk.Education.ExploreEducationStatistics.Content.Model;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

public interface IRolloverReviewService
{
    /// <summary>
    /// Creates a row at <see cref="RolloverReviewStatus.NeedsReview"/> for each item. Skips any item that already
    /// has one.
    /// </summary>
    Task CreateReviewItemsIfNotExist(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        IReadOnlyCollection<ItemIdAndSourceId> items
    );

    /// <summary>Moves a data file's row to <see cref="RolloverReviewStatus.MappingConfirmed"/>.</summary>
    Task ConfirmMapping(Guid releaseVersionId, Guid fileId);

    /// <summary>
    /// Moves a data block's or footnote's row to <see cref="RolloverReviewStatus.ValidatedWithChanges"/> or
    /// <see cref="RolloverReviewStatus.ValidatedUnchanged"/>.
    /// </summary>
    Task RecordValidation(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId, bool hasChanges);

    /// <summary>Moves a row back to <see cref="RolloverReviewStatus.NeedsReview"/>.</summary>
    Task ResetToNeedsReview(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId);

    /// <summary>
    /// Deletes the items' rows, when the items graduate or are deleted. Skips any item that doesn't have one.
    /// </summary>
    Task RemoveReviewItems(Guid releaseVersionId, RolloverReviewItemType itemType, IReadOnlyCollection<Guid> itemIds);

    /// <summary>The item's row, whatever its status, or null if it has none.</summary>
    Task<RolloverReviewItem?> Find(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId);

    /// <summary>Every row, whatever its status. Rows are deleted when their item graduates.</summary>
    Task<List<RolloverReviewItem>> List(Guid releaseVersionId, RolloverReviewItemType itemType);

    /// <inheritdoc cref="List"/>
    Task<int> Count(Guid releaseVersionId, RolloverReviewItemType itemType);

    /// <summary>Items still at <see cref="RolloverReviewStatus.NeedsReview"/>, which a person needs to act on.</summary>
    Task<int> CountNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType);
}

/// <param name="SourceItemId">The template item it was copied from. Data files don't have one.</param>
public record ItemIdAndSourceId(Guid ItemId, Guid? SourceItemId = null);
