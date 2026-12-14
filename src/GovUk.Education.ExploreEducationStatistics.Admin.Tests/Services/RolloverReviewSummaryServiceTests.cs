#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Security;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.PermissionTestUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class RolloverReviewSummaryServiceTests
{
    private readonly DataFixture _dataFixture = new();

    [Fact]
    public async Task GivenNothingNeedsReview_ReturnsZeros()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(0, summary.DataFilesNeedingReview);
        Assert.Equal(NoDependents, summary.DataBlocks);
        Assert.Equal(NoDependents, summary.Footnotes);
        Assert.Equal(
            new RolloverChecklistSummaryViewModel
            {
                DataFilesNotUpdated = 0,
                DataBlocksNeedingReview = 0,
                FootnotesNeedingReview = 0,
                ContentSectionsNeedingText = 0,
                AllResolved = true,
            },
            summary.Checklist
        );
    }

    [Fact]
    public async Task CountsOnlyDataFilesThatStillNeedReview()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, Guid.NewGuid()),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                Guid.NewGuid(),
                RolloverReviewStatus.MappingConfirmed
            ),
            // Another release version's row.
            ReviewItem(
                _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease()),
                RolloverReviewItemType.DataFile,
                Guid.NewGuid()
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(1, summary.DataFilesNeedingReview);
    }

    [Fact]
    public async Task DataBlocks_SplitByWhetherTheirDataFileStillNeedsReview()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        var subjectNeedingReviewId = Guid.NewGuid();
        var otherSubjectNeedingReviewId = Guid.NewGuid();
        var subjectMappingConfirmedId = Guid.NewGuid();

        var fileNeedingReview = DataFile(releaseVersion, subjectNeedingReviewId);
        var otherFileNeedingReview = DataFile(releaseVersion, otherSubjectNeedingReviewId);
        var fileMappingConfirmed = DataFile(releaseVersion, subjectMappingConfirmedId);

        // Two data blocks waiting on the same file, which counts once towards the data files awaited.
        var awaitingDataBlock1 = DataBlock(releaseVersion, subjectNeedingReviewId);
        var awaitingDataBlock2 = DataBlock(releaseVersion, subjectNeedingReviewId);

        // Waiting on a different file, so two data files are awaited in total.
        var awaitingOtherFileDataBlock = DataBlock(releaseVersion, otherSubjectNeedingReviewId);

        var readyDataBlock = DataBlock(releaseVersion, subjectMappingConfirmedId);

        // Its subject has no data file in this release, so there's nothing to wait on.
        var noDataFileDataBlock = DataBlock(releaseVersion, Guid.NewGuid());

        // Already validated, so not counted.
        var validatedDataBlock = DataBlock(releaseVersion, subjectNeedingReviewId);

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, fileNeedingReview.FileId),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, otherFileNeedingReview.FileId),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                fileMappingConfirmed.FileId,
                RolloverReviewStatus.MappingConfirmed
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                awaitingDataBlock1.LatestDraftVersionId!.Value
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                awaitingDataBlock2.LatestDraftVersionId!.Value
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                awaitingOtherFileDataBlock.LatestDraftVersionId!.Value
            ),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataBlock, readyDataBlock.LatestDraftVersionId!.Value),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                noDataFileDataBlock.LatestDraftVersionId!.Value
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                validatedDataBlock.LatestDraftVersionId!.Value,
                RolloverReviewStatus.ValidatedUnchanged
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(fileNeedingReview, otherFileNeedingReview, fileMappingConfirmed);
            contentDbContext.DataBlocks.AddRange(
                awaitingDataBlock1,
                awaitingDataBlock2,
                awaitingOtherFileDataBlock,
                readyDataBlock,
                noDataFileDataBlock,
                validatedDataBlock
            );
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(
            new RolloverDependentsReviewSummaryViewModel
            {
                AwaitingDataFile = 3,
                DataFilesAwaited = 2,
                ReadyToValidate = 2,
            },
            summary.DataBlocks
        );
    }

    [Fact]
    public async Task Footnotes_AwaitDataFilesOnlyIfEveryLinkedDataFileStillNeedsReview()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        Subject subjectA = _dataFixture.DefaultSubject();

        Subject subjectB = _dataFixture
            .DefaultSubject()
            .WithFilters(_dataFixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(1))
            .WithIndicatorGroups(
                _dataFixture
                    .DefaultIndicatorGroup()
                    .WithIndicators(_dataFixture.DefaultIndicator().Generate(1))
                    .Generate(1)
            );

        Subject subjectMappingConfirmed = _dataFixture.DefaultSubject();

        var fileA = DataFile(releaseVersion, subjectA.Id);
        var fileB = DataFile(releaseVersion, subjectB.Id);
        var fileMappingConfirmed = DataFile(releaseVersion, subjectMappingConfirmed.Id);

        // Waiting on file A.
        Footnote onSubjectA = _dataFixture.DefaultFootnote().WithSubjects([subjectA]);

        // Waiting on file B, each linked to subject B a different way.
        Footnote onFilterOfB = _dataFixture.DefaultFootnote().WithFilters(subjectB.Filters);
        Footnote onFilterGroupOfB = _dataFixture.DefaultFootnote().WithFilterGroups(subjectB.Filters[0].FilterGroups);
        Footnote onFilterItemOfB = _dataFixture
            .DefaultFootnote()
            .WithFilterItems(subjectB.Filters[0].FilterGroups[0].FilterItems);
        Footnote onIndicatorOfB = _dataFixture.DefaultFootnote().WithIndicators(subjectB.IndicatorGroups[0].Indicators);

        // Waiting on both files A and B, which still count once each towards the data files awaited.
        Footnote sharedBetweenAAndB = _dataFixture.DefaultFootnote().WithSubjects([subjectA, subjectB]);

        // Can be validated against the file whose mapping is confirmed, even though file A still needs review.
        Footnote sharedWithConfirmedFile = _dataFixture
            .DefaultFootnote()
            .WithSubjects([subjectA, subjectMappingConfirmed]);

        // Already validated, so not counted.
        Footnote validated = _dataFixture.DefaultFootnote().WithSubjects([subjectA]);

        Footnote[] footnotes =
        [
            onSubjectA,
            onFilterOfB,
            onFilterGroupOfB,
            onFilterItemOfB,
            onIndicatorOfB,
            sharedBetweenAAndB,
            sharedWithConfirmedFile,
            validated,
        ];

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, fileA.FileId),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, fileB.FileId),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                fileMappingConfirmed.FileId,
                RolloverReviewStatus.MappingConfirmed
            ),
            .. footnotes.Select(footnote =>
                ReviewItem(
                    releaseVersion,
                    RolloverReviewItemType.Footnote,
                    footnote.Id,
                    footnote == validated ? RolloverReviewStatus.ValidatedWithChanges : RolloverReviewStatus.NeedsReview
                )
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(fileA, fileB, fileMappingConfirmed);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.Subject.AddRange(subjectA, subjectB, subjectMappingConfirmed);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(
            new RolloverDependentsReviewSummaryViewModel
            {
                AwaitingDataFile = 6,
                DataFilesAwaited = 2,
                ReadyToValidate = 1,
            },
            summary.Footnotes
        );
    }

    [Fact]
    public async Task Checklist_CountsDependentsNeedingReviewAndEveryDataFileNotUpdated()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        ContentSection[] contentSections =
        [
            new() { ReleaseVersion = releaseVersion, Type = ContentSectionType.Generic },
            new()
            {
                ReleaseVersion = releaseVersion,
                Type = ContentSectionType.Generic,
                Content = [new HtmlBlock { Body = "<p>Text</p>" }],
            },
            new() { ReleaseVersion = releaseVersion, Type = ContentSectionType.Headlines },
        ];

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, Guid.NewGuid()),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                Guid.NewGuid(),
                RolloverReviewStatus.MappingConfirmed
            ),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataBlock, Guid.NewGuid()),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                Guid.NewGuid(),
                RolloverReviewStatus.ValidatedUnchanged
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.Footnote,
                Guid.NewGuid(),
                RolloverReviewStatus.ValidatedWithChanges
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ContentSections.AddRange(contentSections);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(
            new RolloverChecklistSummaryViewModel
            {
                DataFilesNotUpdated = 2,
                DataBlocksNeedingReview = 1,
                FootnotesNeedingReview = 0,
                ContentSectionsNeedingText = 1,
                AllResolved = false,
            },
            summary.Checklist
        );
    }

    [Fact]
    public async Task Checklist_CountsSectionsOfAnyTypeWithAnEmptyTextBlock_AndEmptyGenericSections()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());
        ReleaseVersion otherReleaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease());

        ContentSection[] contentSections =
        [
            // Counted
            new() { ReleaseVersion = releaseVersion, Type = ContentSectionType.Generic },
            new()
            {
                ReleaseVersion = releaseVersion,
                Type = ContentSectionType.Generic,
                Content = [new HtmlBlock { Body = "<p>Text</p>" }, new HtmlBlock { Body = "" }],
            },
            new()
            {
                ReleaseVersion = releaseVersion,
                Type = ContentSectionType.Generic,
                Content = [new HtmlBlock { Body = "" }, new HtmlBlock { Body = "" }],
            },
            new()
            {
                ReleaseVersion = releaseVersion,
                Type = ContentSectionType.Headlines,
                Content = [new HtmlBlock { Body = "" }],
            },
            // Not counted
            new()
            {
                ReleaseVersion = releaseVersion,
                Type = ContentSectionType.Generic,
                Content = [new HtmlBlock { Body = "<p>Text</p>" }],
            },
            new() { ReleaseVersion = releaseVersion, Type = ContentSectionType.Warning },
            new()
            {
                ReleaseVersion = otherReleaseVersion,
                Type = ContentSectionType.Generic,
                Content = [new HtmlBlock { Body = "" }],
            },
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion, otherReleaseVersion);
            contentDbContext.ContentSections.AddRange(contentSections);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(4, summary.Checklist.ContentSectionsNeedingText);
        Assert.False(summary.Checklist.AllResolved);
    }

    [Fact]
    public async Task Checklist_GivenOnlyValidatedDependentsLeft_IsNotAllResolved()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                Guid.NewGuid(),
                RolloverReviewStatus.ValidatedUnchanged
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.Footnote,
                Guid.NewGuid(),
                RolloverReviewStatus.ValidatedWithChanges
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        var summary = await GetSummary(contextId, releaseVersion.Id);

        Assert.Equal(
            new RolloverChecklistSummaryViewModel
            {
                DataFilesNotUpdated = 0,
                DataBlocksNeedingReview = 0,
                FootnotesNeedingReview = 0,
                ContentSectionsNeedingText = 0,
                AllResolved = false,
            },
            summary.Checklist
        );
    }

    [Fact]
    public async Task GivenUserCannotViewReleaseVersion_ReturnsForbidden()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            await contentDbContext.SaveChangesAsync();
        }

        await PolicyCheckBuilder<ContentSecurityPolicies>()
            .SetupResourceCheckToFailWithMatcher<ReleaseVersion>(
                rv => rv.Id == releaseVersion.Id,
                ContentSecurityPolicies.CanViewSpecificReleaseVersion
            )
            .AssertForbidden(async userService =>
            {
                await using var contentDbContext = InMemoryApplicationDbContext(contextId);
                await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
                return await BuildService(contentDbContext, statisticsDbContext, userService.Object)
                    .GetSummary(releaseVersion.Id);
            });
    }

    [Fact]
    public async Task GivenReleaseVersionDoesNotExist_ReturnsNotFound()
    {
        await using var contentDbContext = InMemoryApplicationDbContext();
        await using var statisticsDbContext = InMemoryStatisticsDbContext();

        var result = await BuildService(contentDbContext, statisticsDbContext).GetSummary(Guid.NewGuid());

        result.AssertNotFound();
    }

    private static readonly RolloverDependentsReviewSummaryViewModel NoDependents = new()
    {
        AwaitingDataFile = 0,
        DataFilesAwaited = 0,
        ReadyToValidate = 0,
    };

    private ReleaseFile DataFile(ReleaseVersion releaseVersion, Guid subjectId) =>
        _dataFixture
            .DefaultReleaseFile()
            .WithReleaseVersion(releaseVersion)
            .WithFile(_dataFixture.DefaultFile(FileType.Data).WithSubjectId(subjectId));

    private DataBlock DataBlock(ReleaseVersion releaseVersion, Guid subjectId) =>
        _dataFixture
            .DefaultDataBlock()
            .WithLatestDraftVersion(
                _dataFixture.DefaultDataBlockVersion().WithReleaseVersion(releaseVersion).WithSubjectId(subjectId)
            );

    private static RolloverReviewItem ReviewItem(
        ReleaseVersion releaseVersion,
        RolloverReviewItemType itemType,
        Guid itemId,
        RolloverReviewStatus status = RolloverReviewStatus.NeedsReview
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReleaseVersionId = releaseVersion.Id,
            ItemType = itemType,
            ItemId = itemId,
            Status = status,
            Created = DateTime.UtcNow,
        };

    private static async Task<RolloverReviewSummaryViewModel> GetSummary(string contextId, Guid releaseVersionId)
    {
        await using var contentDbContext = InMemoryApplicationDbContext(contextId);
        await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

        var result = await BuildService(contentDbContext, statisticsDbContext).GetSummary(releaseVersionId);

        return result.AssertRight();
    }

    private static RolloverReviewSummaryService BuildService(
        ContentDbContext contentDbContext,
        StatisticsDbContext statisticsDbContext,
        IUserService? userService = null
    ) =>
        new(
            contentDbContext,
            new PersistenceHelper<ContentDbContext>(contentDbContext),
            new RolloverReviewService(contentDbContext),
            new RolloverDependentsService(
                contentDbContext,
                statisticsDbContext,
                new RolloverReviewService(contentDbContext)
            ),
            userService ?? AlwaysTrueUserService().Object
        );
}
