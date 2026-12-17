#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class RolloverDependentsServiceTests
{
    private readonly DataFixture _dataFixture = new();

    [Fact]
    public async Task DataBlocks_ReturnsAStatusForEveryDataBlockThatHasNotGraduated()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        var subjectNeedingReviewId = Guid.NewGuid();
        var subjectMappingConfirmedId = Guid.NewGuid();

        var fileNeedingReview = DataFile(releaseVersion, subjectNeedingReviewId);
        var fileMappingConfirmed = DataFile(releaseVersion, subjectMappingConfirmedId);

        var pendingDataBlock = DataBlock(releaseVersion, subjectNeedingReviewId);
        var readyDataBlock = DataBlock(releaseVersion, subjectMappingConfirmedId);
        var validatedWithChangesDataBlock = DataBlock(releaseVersion, subjectMappingConfirmedId);
        var validatedUnchangedDataBlock = DataBlock(releaseVersion, subjectNeedingReviewId);

        var graduatedDataBlock = DataBlock(releaseVersion, subjectNeedingReviewId);

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, fileNeedingReview.FileId),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                fileMappingConfirmed.FileId,
                RolloverReviewStatus.MappingConfirmed
            ),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataBlock, pendingDataBlock.LatestDraftVersionId!.Value),
            ReviewItem(releaseVersion, RolloverReviewItemType.DataBlock, readyDataBlock.LatestDraftVersionId!.Value),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                validatedWithChangesDataBlock.LatestDraftVersionId!.Value,
                RolloverReviewStatus.ValidatedWithChanges
            ),
            ReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                validatedUnchangedDataBlock.LatestDraftVersionId!.Value,
                RolloverReviewStatus.ValidatedUnchanged
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(fileNeedingReview, fileMappingConfirmed);
            contentDbContext.DataBlocks.AddRange(
                pendingDataBlock,
                readyDataBlock,
                validatedWithChangesDataBlock,
                validatedUnchangedDataBlock,
                graduatedDataBlock
            );
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        var statuses = await GetStatusesByDependentId(contextId, releaseVersion.Id, RolloverReviewItemType.DataBlock);

        Assert.Equal(4, statuses.Count);
        Assert.DoesNotContain(graduatedDataBlock.LatestDraftVersionId!.Value, statuses.Keys);

        var pendingStatus = statuses[pendingDataBlock.LatestDraftVersionId!.Value];
        Assert.Equal(RolloverDependentStatus.DataFilePending, pendingStatus.Status);
        Assert.Equal([fileNeedingReview.FileId], pendingStatus.PendingDataFileIds);

        var readyStatus = statuses[readyDataBlock.LatestDraftVersionId!.Value];
        Assert.Equal(RolloverDependentStatus.ValidationRequired, readyStatus.Status);
        Assert.Empty(readyStatus.PendingDataFileIds);

        var validatedWithChangesStatus = statuses[validatedWithChangesDataBlock.LatestDraftVersionId!.Value];
        Assert.Equal(RolloverDependentStatus.ValidatedWithChanges, validatedWithChangesStatus.Status);
        Assert.Empty(validatedWithChangesStatus.PendingDataFileIds);

        var validatedUnchangedStatus = statuses[validatedUnchangedDataBlock.LatestDraftVersionId!.Value];
        Assert.Equal(RolloverDependentStatus.ValidatedUnchanged, validatedUnchangedStatus.Status);
        Assert.Empty(validatedUnchangedStatus.PendingDataFileIds);
    }

    [Fact]
    public async Task Footnotes_PendingOnlyWhenEveryLinkedDataFileNeedsReview_AndListsEachOfThem()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        Subject subjectA = _dataFixture.DefaultSubject();
        Subject subjectB = _dataFixture.DefaultSubject();
        Subject subjectMappingConfirmed = _dataFixture.DefaultSubject();

        var fileA = DataFile(releaseVersion, subjectA.Id);
        var fileB = DataFile(releaseVersion, subjectB.Id);
        var fileMappingConfirmed = DataFile(releaseVersion, subjectMappingConfirmed.Id);

        Footnote sharedBetweenAAndB = _dataFixture.DefaultFootnote().WithSubjects([subjectA, subjectB]);
        Footnote sharedWithConfirmedFile = _dataFixture
            .DefaultFootnote()
            .WithSubjects([subjectA, subjectMappingConfirmed]);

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
            ReviewItem(releaseVersion, RolloverReviewItemType.Footnote, sharedBetweenAAndB.Id),
            ReviewItem(releaseVersion, RolloverReviewItemType.Footnote, sharedWithConfirmedFile.Id),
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
            statisticsDbContext.Footnote.AddRange(sharedBetweenAAndB, sharedWithConfirmedFile);
            await statisticsDbContext.SaveChangesAsync();
        }

        var statuses = await GetStatusesByDependentId(contextId, releaseVersion.Id, RolloverReviewItemType.Footnote);

        var sharedBetweenAAndBStatus = statuses[sharedBetweenAAndB.Id];
        Assert.Equal(RolloverDependentStatus.DataFilePending, sharedBetweenAAndBStatus.Status);
        Assert.Equal(new[] { fileA.FileId, fileB.FileId }.Order(), sharedBetweenAAndBStatus.PendingDataFileIds.Order());

        var sharedWithConfirmedFileStatus = statuses[sharedWithConfirmedFile.Id];
        Assert.Equal(RolloverDependentStatus.ValidationRequired, sharedWithConfirmedFileStatus.Status);
        Assert.Empty(sharedWithConfirmedFileStatus.PendingDataFileIds);
    }

    [Fact]
    public async Task Footnotes_OnlyRolledOverDataFilesCount()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        Subject rolledOverSubject = _dataFixture.DefaultSubject();
        Subject newSubject = _dataFixture.DefaultSubject();

        var rolledOverFile = DataFile(releaseVersion, rolledOverSubject.Id);
        var newFile = DataFile(releaseVersion, newSubject.Id);

        Footnote sharedWithNewFile = _dataFixture.DefaultFootnote().WithSubjects([rolledOverSubject, newSubject]);
        Footnote onlyOnNewFile = _dataFixture.DefaultFootnote().WithSubjects([newSubject]);

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, rolledOverFile.FileId),
            ReviewItem(releaseVersion, RolloverReviewItemType.Footnote, sharedWithNewFile.Id),
            ReviewItem(releaseVersion, RolloverReviewItemType.Footnote, onlyOnNewFile.Id),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(rolledOverFile, newFile);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.Subject.AddRange(rolledOverSubject, newSubject);
            statisticsDbContext.Footnote.AddRange(sharedWithNewFile, onlyOnNewFile);
            await statisticsDbContext.SaveChangesAsync();
        }

        var statuses = await GetStatusesByDependentId(contextId, releaseVersion.Id, RolloverReviewItemType.Footnote);

        var sharedWithNewFileStatus = statuses[sharedWithNewFile.Id];
        Assert.Equal(RolloverDependentStatus.DataFilePending, sharedWithNewFileStatus.Status);
        Assert.Equal([rolledOverFile.FileId], sharedWithNewFileStatus.PendingDataFileIds);

        var onlyOnNewFileStatus = statuses[onlyOnNewFile.Id];
        Assert.Equal(RolloverDependentStatus.ValidationRequired, onlyOnNewFileStatus.Status);
        Assert.Empty(onlyOnNewFileStatus.PendingDataFileIds);
    }

    [Fact]
    public async Task GivenNoReviewItems_ReturnsEmpty()
    {
        await using var contentDbContext = InMemoryApplicationDbContext();
        await using var statisticsDbContext = InMemoryStatisticsDbContext();

        var statuses = await BuildService(contentDbContext, statisticsDbContext)
            .GetStatusesByDependentId(Guid.NewGuid(), RolloverReviewItemType.Footnote);

        Assert.Empty(statuses);
    }

    [Fact]
    public async Task GivenItemTypeThatDoesNotDependOnDataFiles_Throws()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        RolloverReviewItem[] reviewItems =
        [
            ReviewItem(releaseVersion, RolloverReviewItemType.DataFile, Guid.NewGuid()),
        ];

        await using var contentDbContext = InMemoryApplicationDbContext();
        await using var statisticsDbContext = InMemoryStatisticsDbContext();
        contentDbContext.ReleaseVersions.Add(releaseVersion);
        contentDbContext.RolloverReviewItems.AddRange(reviewItems);
        await contentDbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            BuildService(contentDbContext, statisticsDbContext)
                .GetStatusesByDependentId(releaseVersion.Id, RolloverReviewItemType.DataFile)
        );
    }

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

    private static async Task<Dictionary<Guid, RolloverItemStatusViewModel>> GetStatusesByDependentId(
        string contextId,
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    )
    {
        await using var contentDbContext = InMemoryApplicationDbContext(contextId);
        await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

        return await BuildService(contentDbContext, statisticsDbContext)
            .GetStatusesByDependentId(releaseVersionId, itemType);
    }

    private static RolloverDependentsService BuildService(
        ContentDbContext contentDbContext,
        StatisticsDbContext statisticsDbContext
    ) => new(contentDbContext, statisticsDbContext, new RolloverReviewService(contentDbContext));
}
