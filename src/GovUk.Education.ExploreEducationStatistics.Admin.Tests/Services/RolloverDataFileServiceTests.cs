#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static Moq.MockBehavior;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class RolloverDataFileServiceTests
{
    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task ConfirmDataFileUnchanged_GraduatesTheDataFileAndDependentsWithNoOtherRolledOverDataFile()
    {
        ReleaseVersion releaseVersion = _fixture.DefaultReleaseVersion().WithRelease(_fixture.DefaultRelease());

        Subject subjectA = _fixture.DefaultSubject();
        Subject subjectB = _fixture.DefaultSubject();
        Subject newSubject = _fixture.DefaultSubject();

        var fileA = DataFile(releaseVersion, subjectA.Id);
        var fileB = DataFile(releaseVersion, subjectB.Id);
        var newFile = DataFile(releaseVersion, newSubject.Id);

        var dataBlockOnA = DataBlock(releaseVersion, subjectA.Id);
        var validatedDataBlockOnA = DataBlock(releaseVersion, subjectA.Id);
        var dataBlockOnB = DataBlock(releaseVersion, subjectB.Id);

        Footnote footnoteOnA = _fixture.DefaultFootnote().WithSubjects([subjectA]);
        Footnote footnoteOnAAndNewFile = _fixture.DefaultFootnote().WithSubjects([subjectA, newSubject]);
        Footnote footnoteOnAAndB = _fixture.DefaultFootnote().WithSubjects([subjectA, subjectB]);

        RolloverReviewItem[] reviewItems =
        [
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, fileA.FileId),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataFile,
                fileB.FileId,
                RolloverReviewStatus.MappingConfirmed
            ),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                dataBlockOnA.LatestDraftVersionId!.Value
            ),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                validatedDataBlockOnA.LatestDraftVersionId!.Value,
                RolloverReviewStatus.ValidatedUnchanged
            ),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                dataBlockOnB.LatestDraftVersionId!.Value
            ),
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.Footnote, footnoteOnA.Id),
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.Footnote, footnoteOnAAndNewFile.Id),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.Footnote,
                footnoteOnAAndB.Id,
                RolloverReviewStatus.ValidatedWithChanges
            ),
        ];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(fileA, fileB, newFile);
            contentDbContext.DataBlocks.AddRange(dataBlockOnA, validatedDataBlockOnA, dataBlockOnB);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.Subject.AddRange(subjectA, subjectB, newSubject);
            statisticsDbContext.Footnote.AddRange(footnoteOnA, footnoteOnAAndNewFile, footnoteOnAAndB);
            await statisticsDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var result = await BuildService(contentDbContext, statisticsDbContext, fileA.File)
                .ConfirmDataFileUnchanged(releaseVersion.Id, fileA.FileId);

            result.AssertRight();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var remaining = await contentDbContext
                .RolloverReviewItems.Select(i => new { i.ItemId, i.Status })
                .ToListAsync();

            Assert.Equivalent(
                new[]
                {
                    new { ItemId = fileB.FileId, Status = RolloverReviewStatus.MappingConfirmed },
                    new
                    {
                        ItemId = dataBlockOnB.LatestDraftVersionId!.Value,
                        Status = RolloverReviewStatus.NeedsReview,
                    },
                    new { ItemId = footnoteOnAAndB.Id, Status = RolloverReviewStatus.ValidatedWithChanges },
                },
                remaining
            );
        }
    }

    [Fact]
    public async Task ConfirmDataFileUnchanged_GivenReplacementInProgress_ReturnsValidationError()
    {
        ReleaseVersion releaseVersion = _fixture.DefaultReleaseVersion().WithRelease(_fixture.DefaultRelease());

        var dataFile = DataFile(releaseVersion, Guid.NewGuid());

        ReleaseFile replacementFile = _fixture
            .DefaultReleaseFile()
            .WithReleaseVersion(releaseVersion)
            .WithFile(_fixture.DefaultFile(FileType.Data).WithReplacingId(dataFile.FileId));

        var reviewItem = RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, dataFile.FileId);

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(dataFile, replacementFile);
            contentDbContext.RolloverReviewItems.Add(reviewItem);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var result = await BuildService(contentDbContext, statisticsDbContext, dataFile.File)
                .ConfirmDataFileUnchanged(releaseVersion.Id, dataFile.FileId);

            result.AssertBadRequest(ValidationErrorMessages.RolloverDataFileReplacementInProgress);
            Assert.Single(contentDbContext.RolloverReviewItems);
        }
    }

    [Fact]
    public async Task ConfirmDataFileUnchanged_GivenReplacementUploadInProgress_ReturnsValidationError()
    {
        ReleaseVersion releaseVersion = _fixture.DefaultReleaseVersion().WithRelease(_fixture.DefaultRelease());

        var dataFile = DataFile(releaseVersion, Guid.NewGuid());

        DataSetUpload replacementUpload = _fixture
            .DefaultDataSetUpload()
            .WithReleaseVersionId(releaseVersion.Id)
            .WithReplacingFileId(dataFile.FileId);

        var reviewItem = RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, dataFile.FileId);

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.Add(dataFile);
            contentDbContext.DataSetUploads.Add(replacementUpload);
            contentDbContext.RolloverReviewItems.Add(reviewItem);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var result = await BuildService(contentDbContext, statisticsDbContext, dataFile.File)
                .ConfirmDataFileUnchanged(releaseVersion.Id, dataFile.FileId);

            result.AssertBadRequest(ValidationErrorMessages.RolloverDataFileReplacementInProgress);
            Assert.Single(contentDbContext.RolloverReviewItems);
        }
    }

    [Theory]
    [InlineData(RolloverReviewStatus.MappingConfirmed)]
    [InlineData(null)]
    public async Task ConfirmDataFileUnchanged_GivenDataFileNotAwaitingReview_ReturnsValidationError(
        RolloverReviewStatus? status
    )
    {
        ReleaseVersion releaseVersion = _fixture.DefaultReleaseVersion().WithRelease(_fixture.DefaultRelease());

        var dataFile = DataFile(releaseVersion, Guid.NewGuid());

        RolloverReviewItem[] reviewItems = status is null
            ? []
            : [RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, dataFile.FileId, status.Value)];

        var contextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.Add(dataFile);
            contentDbContext.RolloverReviewItems.AddRange(reviewItems);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var result = await BuildService(contentDbContext, statisticsDbContext, dataFile.File)
                .ConfirmDataFileUnchanged(releaseVersion.Id, dataFile.FileId);

            result.AssertBadRequest(ValidationErrorMessages.RolloverDataFileNotAwaitingReview);
            Assert.Equal(reviewItems.Length, contentDbContext.RolloverReviewItems.Count());
        }
    }

    private static RolloverDataFileService BuildService(
        ContentDbContext contentDbContext,
        StatisticsDbContext statisticsDbContext,
        File dataFile
    )
    {
        var releaseFileService = new Mock<IReleaseFileService>(Strict);
        releaseFileService
            .Setup(mock => mock.CheckFileExists(It.IsAny<Guid>(), dataFile.Id, FileType.Data))
            .ReturnsAsync(dataFile);

        var rolloverReviewService = new RolloverReviewService(contentDbContext);

        return new RolloverDataFileService(
            contentDbContext,
            releaseFileService.Object,
            rolloverReviewService,
            new RolloverDependentsService(contentDbContext, statisticsDbContext, rolloverReviewService),
            MockUtils.AlwaysTrueUserService().Object
        );
    }

    private ReleaseFile DataFile(ReleaseVersion releaseVersion, Guid subjectId) =>
        _fixture
            .DefaultReleaseFile()
            .WithReleaseVersion(releaseVersion)
            .WithFile(_fixture.DefaultFile(FileType.Data).WithSubjectId(subjectId));

    private DataBlock DataBlock(ReleaseVersion releaseVersion, Guid subjectId) =>
        _fixture
            .DefaultDataBlock()
            .WithLatestDraftVersion(
                _fixture.DefaultDataBlockVersion().WithReleaseVersion(releaseVersion).WithSubjectId(subjectId)
            );

    private static RolloverReviewItem RolloverReviewItem(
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
        };
}
