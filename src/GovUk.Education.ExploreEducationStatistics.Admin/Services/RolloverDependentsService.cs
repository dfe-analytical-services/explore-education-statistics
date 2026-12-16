#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverDependentsService(
    ContentDbContext contentDbContext,
    StatisticsDbContext statisticsDbContext,
    IRolloverReviewService rolloverReviewService
) : IRolloverDependentsService
{
    public async Task<Dictionary<Guid, RolloverItemStatusViewModel>> GetStatusesByDependentId(
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    )
    {
        var dependents = await ListDependents(releaseVersionId, itemType);

        return dependents.ToDictionary(d => d.ReviewItem.ItemId, BuildStatus);
    }

    public async Task<List<Guid>> ListDependentIdsWhoseOnlyRolledOverDataFileIs(
        Guid releaseVersionId,
        RolloverReviewItemType itemType,
        Guid dataFileId
    )
    {
        var dependents = await ListDependents(releaseVersionId, itemType);

        return dependents
            .Where(d =>
                d.RolledOverDataFileStatusesByFileId.Count == 1
                && d.RolledOverDataFileStatusesByFileId.ContainsKey(dataFileId)
            )
            .Select(d => d.ReviewItem.ItemId)
            .ToList();
    }

    private async Task<List<RolloverDependent>> ListDependents(Guid releaseVersionId, RolloverReviewItemType itemType)
    {
        var reviewItems = await rolloverReviewService.List(releaseVersionId, itemType);

        if (reviewItems.Count == 0)
        {
            return [];
        }

        var itemIds = reviewItems.Select(i => i.ItemId).ToHashSet();

        var subjectIdsByItemId = itemType switch
        {
            RolloverReviewItemType.DataBlock => await GetDataBlockSubjectIds(itemIds),
            RolloverReviewItemType.Footnote => await GetFootnoteSubjectIds(itemIds),
            _ => throw new ArgumentException($"Only data blocks and footnotes depend on data files, not {itemType}."),
        };

        var dataFileIdsBySubjectId = await GetDataFileIdsBySubjectId(releaseVersionId);
        var dataFileStatusesByFileId = await GetDataFileStatusesByFileId(releaseVersionId);

        return reviewItems
            .Select(i => new RolloverDependent(
                i,
                GetRolledOverDataFileStatusesByFileId(
                    subjectIdsByItemId.GetValueOrDefault(i.ItemId, []),
                    dataFileIdsBySubjectId,
                    dataFileStatusesByFileId
                )
            ))
            .ToList();
    }

    private async Task<Dictionary<Guid, HashSet<Guid>>> GetDataBlockSubjectIds(HashSet<Guid> dataBlockVersionIds)
    {
        var dataBlockVersions = await contentDbContext
            .DataBlockVersions.Where(dbv => dataBlockVersionIds.Contains(dbv.Id))
            .Select(dbv => new { dbv.Id, dbv.Query.SubjectId })
            .ToListAsync();

        return dataBlockVersions.ToDictionary(dbv => dbv.Id, dbv => new HashSet<Guid> { dbv.SubjectId });
    }

    private async Task<Dictionary<Guid, HashSet<Guid>>> GetFootnoteSubjectIds(HashSet<Guid> footnoteIds)
    {
        var links = await statisticsDbContext
            .SubjectFootnote.Select(link => new { link.FootnoteId, link.SubjectId })
            .Concat(statisticsDbContext.FilterFootnote.Select(link => new { link.FootnoteId, link.SubjectId }))
            .Concat(statisticsDbContext.FilterGroupFootnote.Select(link => new { link.FootnoteId, link.SubjectId }))
            .Concat(statisticsDbContext.FilterItemFootnote.Select(link => new { link.FootnoteId, link.SubjectId }))
            .Concat(statisticsDbContext.IndicatorFootnote.Select(link => new { link.FootnoteId, link.SubjectId }))
            .Where(link => footnoteIds.Contains(link.FootnoteId))
            .ToListAsync();

        return links
            .GroupBy(link => link.FootnoteId)
            .ToDictionary(group => group.Key, group => group.Select(link => link.SubjectId).ToHashSet());
    }

    private Task<Dictionary<Guid, Guid>> GetDataFileIdsBySubjectId(Guid releaseVersionId) =>
        contentDbContext
            .ReleaseFiles.Where(rf =>
                rf.ReleaseVersionId == releaseVersionId
                && rf.File.Type == FileType.Data
                // Replacements aren't linked to any data blocks or footnotes until they're swapped in.
                && rf.File.ReplacingId == null
            )
            .Select(rf => new { SubjectId = rf.File.SubjectId!.Value, rf.FileId })
            .ToDictionaryAsync(dataFile => dataFile.SubjectId, dataFile => dataFile.FileId);

    private async Task<Dictionary<Guid, RolloverReviewStatus>> GetDataFileStatusesByFileId(Guid releaseVersionId)
    {
        var dataFileReviewItems = await rolloverReviewService.List(releaseVersionId, RolloverReviewItemType.DataFile);

        return dataFileReviewItems.ToDictionary(i => i.ItemId, i => i.Status);
    }

    /// <summary>
    /// Only rolled-over data files (those with a review item) are kept. Newly uploaded ones have nothing to wait on.
    /// </summary>
    private static Dictionary<Guid, RolloverReviewStatus> GetRolledOverDataFileStatusesByFileId(
        HashSet<Guid> subjectIds,
        Dictionary<Guid, Guid> dataFileIdsBySubjectId,
        Dictionary<Guid, RolloverReviewStatus> dataFileStatusesByFileId
    ) =>
        subjectIds
            .Where(dataFileIdsBySubjectId.ContainsKey)
            .Select(s => dataFileIdsBySubjectId[s])
            .Where(dataFileStatusesByFileId.ContainsKey)
            .ToDictionary(f => f, f => dataFileStatusesByFileId[f]);

    private static RolloverItemStatusViewModel BuildStatus(RolloverDependent dependent)
    {
        var reviewItem = dependent.ReviewItem;
        var rolledOverDataFileStatusesByFileId = dependent.RolledOverDataFileStatusesByFileId;

        if (reviewItem.Status != RolloverReviewStatus.NeedsReview)
        {
            return new RolloverItemStatusViewModel
            {
                Status = reviewItem.Status switch
                {
                    RolloverReviewStatus.ValidatedUnchanged => RolloverDependentStatus.ValidatedUnchanged,
                    RolloverReviewStatus.ValidatedWithChanges => RolloverDependentStatus.ValidatedWithChanges,
                    _ => throw new ArgumentOutOfRangeException(
                        nameof(reviewItem),
                        $"A {reviewItem.ItemType} review item can't be {reviewItem.Status}."
                    ),
                },
            };
        }

        // Waiting on its rolled-over data files only if every one of them still needs review. Once any one of them
        // has had its replacement's mapping confirmed, the item can be validated against it.
        if (
            rolledOverDataFileStatusesByFileId.Count > 0
            && rolledOverDataFileStatusesByFileId.Values.All(s => s == RolloverReviewStatus.NeedsReview)
        )
        {
            return new RolloverItemStatusViewModel
            {
                Status = RolloverDependentStatus.DataFilePending,
                PendingDataFileIds = rolledOverDataFileStatusesByFileId.Keys.ToList(),
            };
        }

        return new RolloverItemStatusViewModel { Status = RolloverDependentStatus.ValidationRequired };
    }

    /// <param name="RolledOverDataFileStatusesByFileId">
    /// The rolled-over data files the item uses, with each one's review status.
    /// </param>
    private record RolloverDependent(
        RolloverReviewItem ReviewItem,
        Dictionary<Guid, RolloverReviewStatus> RolledOverDataFileStatusesByFileId
    );
}
