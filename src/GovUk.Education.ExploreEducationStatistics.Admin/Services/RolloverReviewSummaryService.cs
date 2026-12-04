#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class RolloverReviewSummaryService(
    ContentDbContext contentDbContext,
    StatisticsDbContext statisticsDbContext,
    IPersistenceHelper<ContentDbContext> persistenceHelper,
    IRolloverReviewService rolloverReviewService,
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
                var dataFileIdsNeedingReview = await ListItemIdsNeedingReview(
                    releaseVersionId,
                    RolloverReviewItemType.DataFile
                );

                var dataBlockVersionIdsNeedingReview = await ListItemIdsNeedingReview(
                    releaseVersionId,
                    RolloverReviewItemType.DataBlock
                );

                var footnoteIdsNeedingReview = await ListItemIdsNeedingReview(
                    releaseVersionId,
                    RolloverReviewItemType.Footnote
                );

                var dataFileIdsBySubjectId = await GetDataFileIdsBySubjectId(releaseVersionId);
                var subjectIdsByDataBlockVersionId = await GetDataBlockSubjectIds(dataBlockVersionIdsNeedingReview);
                var subjectIdsByFootnoteId = await GetFootnoteSubjectIds(footnoteIdsNeedingReview);

                return new RolloverReviewSummaryViewModel
                {
                    DataFilesNeedingReview = dataFileIdsNeedingReview.Count,
                    DataBlocks = SummariseDependents(
                        subjectIdsByDataBlockVersionId,
                        dataFileIdsBySubjectId,
                        dataFileIdsNeedingReview
                    ),
                    Footnotes = SummariseDependents(
                        subjectIdsByFootnoteId,
                        dataFileIdsBySubjectId,
                        dataFileIdsNeedingReview
                    ),
                };
            });
    }

    private async Task<HashSet<Guid>> ListItemIdsNeedingReview(
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    ) =>
        (await rolloverReviewService.ListNeedingReview(releaseVersionId, itemType))
            .Select(item => item.ItemId)
            .ToHashSet();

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

    private async Task<Dictionary<Guid, HashSet<Guid>>> GetDataBlockSubjectIds(HashSet<Guid> dataBlockVersionIds)
    {
        if (dataBlockVersionIds.Count == 0)
        {
            return [];
        }

        var dataBlockVersions = await contentDbContext
            .DataBlockVersions.Where(dataBlockVersion => dataBlockVersionIds.Contains(dataBlockVersion.Id))
            .Select(dataBlockVersion => new { dataBlockVersion.Id, dataBlockVersion.Query })
            .ToListAsync();

        return dataBlockVersions.ToDictionary(
            dataBlockVersion => dataBlockVersion.Id,
            // A data block always has exactly one subject, but SummariseDependents also handles footnotes, which
            // can have several.
            dataBlockVersion => new HashSet<Guid> { dataBlockVersion.Query.SubjectId }
        );
    }

    /// <summary>
    /// A footnote can apply to a whole subject, or to some of its filters, filter groups, filter items or
    /// indicators, and to more than one subject.
    /// </summary>
    private async Task<Dictionary<Guid, HashSet<Guid>>> GetFootnoteSubjectIds(HashSet<Guid> footnoteIds)
    {
        if (footnoteIds.Count == 0)
        {
            return [];
        }

        var links = new List<(Guid FootnoteId, Guid SubjectId)>();

        links.AddRange(
            (
                await statisticsDbContext
                    .SubjectFootnote.Where(link => footnoteIds.Contains(link.FootnoteId))
                    .Select(link => new { link.FootnoteId, link.SubjectId })
                    .ToListAsync()
            ).Select(link => (link.FootnoteId, link.SubjectId))
        );

        links.AddRange(
            (
                await statisticsDbContext
                    .FilterFootnote.Where(link => footnoteIds.Contains(link.FootnoteId))
                    .Select(link => new { link.FootnoteId, link.Filter.SubjectId })
                    .ToListAsync()
            ).Select(link => (link.FootnoteId, link.SubjectId))
        );

        links.AddRange(
            (
                await statisticsDbContext
                    .FilterGroupFootnote.Where(link => footnoteIds.Contains(link.FootnoteId))
                    .Select(link => new { link.FootnoteId, link.FilterGroup.Filter.SubjectId })
                    .ToListAsync()
            ).Select(link => (link.FootnoteId, link.SubjectId))
        );

        links.AddRange(
            (
                await statisticsDbContext
                    .FilterItemFootnote.Where(link => footnoteIds.Contains(link.FootnoteId))
                    .Select(link => new { link.FootnoteId, link.FilterItem.FilterGroup.Filter.SubjectId })
                    .ToListAsync()
            ).Select(link => (link.FootnoteId, link.SubjectId))
        );

        links.AddRange(
            (
                await statisticsDbContext
                    .IndicatorFootnote.Where(link => footnoteIds.Contains(link.FootnoteId))
                    .Select(link => new { link.FootnoteId, link.Indicator.IndicatorGroup.SubjectId })
                    .ToListAsync()
            ).Select(link => (link.FootnoteId, link.SubjectId))
        );

        // A footnote with no links left still needs reviewing, so it's kept, with no data files to wait on.
        return footnoteIds.ToDictionary(
            footnoteId => footnoteId,
            footnoteId => links.Where(link => link.FootnoteId == footnoteId).Select(link => link.SubjectId).ToHashSet()
        );
    }

    /// <summary>
    /// An item is waiting on its data files only if every one of them still needs review. Once any one of them has
    /// had its replacement's mapping confirmed, the item can be validated against it.
    /// </summary>
    private static RolloverDependentsReviewSummaryViewModel SummariseDependents(
        Dictionary<Guid, HashSet<Guid>> subjectIdsByItemId,
        Dictionary<Guid, Guid> dataFileIdsBySubjectId,
        HashSet<Guid> dataFileIdsNeedingReview
    )
    {
        var dataFileIdsByItemId = subjectIdsByItemId.Values.Select(subjectIds =>
            subjectIds
                .Where(dataFileIdsBySubjectId.ContainsKey)
                .Select(subjectId => dataFileIdsBySubjectId[subjectId])
                .ToHashSet()
        );

        var awaitingDataFile = dataFileIdsByItemId
            .Where(dataFileIds => dataFileIds.Count > 0 && dataFileIds.All(dataFileIdsNeedingReview.Contains))
            .ToList();

        return new RolloverDependentsReviewSummaryViewModel
        {
            AwaitingDataFile = awaitingDataFile.Count,
            DataFilesAwaited = awaitingDataFile.SelectMany(dataFileIds => dataFileIds).Distinct().Count(),
            ReadyToValidate = subjectIdsByItemId.Count - awaitingDataFile.Count,
        };
    }
}
