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
    public async Task<Dictionary<Guid, RolloverItemStatusViewModel>> GetStatuses(
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    )
    {
        var reviewItems = await rolloverReviewService.List(releaseVersionId, itemType);

        if (reviewItems.Count == 0)
        {
            return [];
        }

        var itemIds = reviewItems.Select(item => item.ItemId).ToHashSet();

        var subjectIdsByItemId = itemType switch
        {
            RolloverReviewItemType.DataBlock => await GetDataBlockSubjectIds(itemIds),
            RolloverReviewItemType.Footnote => await GetFootnoteSubjectIds(itemIds),
            _ => throw new ArgumentException($"Only data blocks and footnotes depend on data files, not {itemType}."),
        };

        var dataFileIdsBySubjectId = await GetDataFileIdsBySubjectId(releaseVersionId);

        var dataFileIdsByItemId = subjectIdsByItemId.ToDictionary(
            entry => entry.Key,
            entry =>
                entry
                    .Value.Where(dataFileIdsBySubjectId.ContainsKey)
                    .Select(subjectId => dataFileIdsBySubjectId[subjectId])
                    .ToHashSet()
        );

        var dataFileReviewItems = await rolloverReviewService.List(releaseVersionId, RolloverReviewItemType.DataFile);
        var dataFileStatuses = dataFileReviewItems.ToDictionary(item => item.ItemId, item => item.Status);

        return reviewItems.ToDictionary(
            item => item.ItemId,
            item => BuildStatus(item, dataFileIdsByItemId, dataFileStatuses)
        );
    }

    private async Task<Dictionary<Guid, HashSet<Guid>>> GetDataBlockSubjectIds(HashSet<Guid> dataBlockVersionIds)
    {
        var dataBlockVersions = await contentDbContext
            .DataBlockVersions.Where(dataBlockVersion => dataBlockVersionIds.Contains(dataBlockVersion.Id))
            .Select(dataBlockVersion => new { dataBlockVersion.Id, dataBlockVersion.Query.SubjectId })
            .ToListAsync();

        return dataBlockVersions.ToDictionary(
            dataBlockVersion => dataBlockVersion.Id,
            dataBlockVersion => new HashSet<Guid> { dataBlockVersion.SubjectId }
        );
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
            .ReleaseFiles.Where(releaseFile =>
                releaseFile.ReleaseVersionId == releaseVersionId
                && releaseFile.File.Type == FileType.Data
                // Replacements aren't linked to any data blocks or footnotes until they're swapped in.
                && releaseFile.File.ReplacingId == null
            )
            .Select(releaseFile => new { SubjectId = releaseFile.File.SubjectId!.Value, releaseFile.FileId })
            .ToDictionaryAsync(dataFile => dataFile.SubjectId, dataFile => dataFile.FileId);

    private static RolloverItemStatusViewModel BuildStatus(
        RolloverReviewItem reviewItem,
        Dictionary<Guid, HashSet<Guid>> dataFileIdsByItemId,
        Dictionary<Guid, RolloverReviewStatus> dataFileStatuses
    )
    {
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

        // Only rolled-over data files (those with a review item) count. Newly uploaded ones have nothing to wait on.
        var rolledOverDataFileIds = dataFileIdsByItemId
            .GetValueOrDefault(reviewItem.ItemId, [])
            .Where(dataFileStatuses.ContainsKey)
            .ToList();

        // Waiting on its rolled-over data files only if every one of them still needs review. Once any one of them
        // has had its replacement's mapping confirmed, the item can be validated against it.
        if (
            rolledOverDataFileIds.Count > 0
            && rolledOverDataFileIds.All(id => dataFileStatuses[id] == RolloverReviewStatus.NeedsReview)
        )
        {
            return new RolloverItemStatusViewModel
            {
                Status = RolloverDependentStatus.DataFilePending,
                PendingDataFileIds = rolledOverDataFileIds,
            };
        }

        return new RolloverItemStatusViewModel { Status = RolloverDependentStatus.ValidationRequired };
    }
}
