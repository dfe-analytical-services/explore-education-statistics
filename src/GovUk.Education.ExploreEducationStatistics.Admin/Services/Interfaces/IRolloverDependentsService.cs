#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

/// <summary>
/// Dependents are the data blocks and footnotes that use rolled-over data files. A dependent's id is its review item's
/// <see cref="RolloverReviewItem.ItemId"/>: a data block's latest <see cref="DataBlockVersion"/> id (not its
/// <see cref="DataBlock"/> id), or a footnote's id.
/// </summary>
public interface IRolloverDependentsService
{
    /// <summary>The rollover status of every data block or footnote with a review item, keyed by dependent id.</summary>
    Task<Dictionary<Guid, RolloverItemStatusViewModel>> GetStatusesByDependentId(
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    );

    /// <summary>
    /// The dependent ids of the data blocks or footnotes with a review item whose only rolled-over data file is this
    /// one, so they graduate with it. Any also using another rolled-over data file are left out: they still wait on
    /// that one.
    /// </summary>
    Task<List<Guid>> ListDependentIdsWhoseOnlyRolledOverDataFileIs(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        Guid dataFileId
    );
}
