#nullable enable
using GovUk.Education.ExploreEducationStatistics.Content.Model;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

public interface IRolloverReviewService
{
    /// <summary>Creates a row at <see cref="RolloverReviewStatus.NeedsReview"/>. Does nothing if one already exists.</summary>
    Task FlagForReview(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId, Guid? sourceItemId = null);

    /// <summary>Moves a data file's row to <see cref="RolloverReviewStatus.MappingConfirmed"/>.</summary>
    Task ConfirmMapping(Guid releaseVersionId, Guid fileId);

    /// <summary>
    /// Moves a data block's or footnote's row to <see cref="RolloverReviewStatus.ValidatedWithChanges"/> or
    /// <see cref="RolloverReviewStatus.ValidatedUnchanged"/>.
    /// </summary>
    Task RecordValidation(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId, bool hasChanges);

    /// <summary>Moves a row back to <see cref="RolloverReviewStatus.NeedsReview"/>.</summary>
    Task ResetToNeedsReview(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId);

    /// <summary>Deletes the row, when the item graduates or is deleted. Does nothing if there isn't one.</summary>
    Task RemoveReviewItem(Guid releaseVersionId, RolloverReviewItemType itemType, Guid itemId);

    /// <summary>Every item that hasn't graduated, whatever its status.</summary>
    Task<List<RolloverReviewItem>> ListNotGraduated(Guid releaseVersionId, RolloverReviewItemType itemType);

    /// <inheritdoc cref="ListNotGraduated"/>
    Task<int> CountNotGraduated(Guid releaseVersionId, RolloverReviewItemType itemType);

    /// <summary>Items still at <see cref="RolloverReviewStatus.NeedsReview"/>, which a person needs to act on.</summary>
    Task<List<RolloverReviewItem>> ListNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType);

    /// <inheritdoc cref="ListNeedingReview"/>
    Task<int> CountNeedingReview(Guid releaseVersionId, RolloverReviewItemType itemType);
}
