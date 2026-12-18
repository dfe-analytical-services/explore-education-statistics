#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Enums;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Public.Data;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.MockBuilders;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.Extensions;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common;
using GovUk.Education.ExploreEducationStatistics.Common.Cache;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Cache;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.MapperUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static Moq.MockBehavior;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using IReleaseVersionRepository = GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.IReleaseVersionRepository;
using Release = GovUk.Education.ExploreEducationStatistics.Content.Model.Release;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;
using StatsReleaseVersion = GovUk.Education.ExploreEducationStatistics.Data.Model.ReleaseVersion;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public abstract class ReleaseVersionServiceTests
{
    private readonly DataFixture _dataFixture = new();
    private readonly OrganisationsValidatorMockBuilder _organisationsValidator = new();
    private static readonly User User = new DataFixture().DefaultUser().WithId(Guid.NewGuid());

    public class GetDeleteDataFilePlanTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var contextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();

                statisticsDbContext.Subject.Add(subject);
                await statisticsDbContext.SaveChangesAsync();
            }

            var dataBlockService = new Mock<IDataBlockService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);

            var deleteDataBlockPlan = new DeleteDataBlockPlanViewModel();
            dataBlockService
                .Setup(service => service.GetDeletePlan(releaseVersion.Id, It.Is<Subject>(s => s.Id == subject.Id)))
                .ReturnsAsync(deleteDataBlockPlan);

            var footnote = new Footnote { Id = Guid.NewGuid() };
            footnoteRepository
                .Setup(service => service.GetFootnotes(releaseVersion.Id, subject.Id))
                .ReturnsAsync([footnote]);

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: statisticsDbContext,
                    dataBlockService: dataBlockService.Object,
                    footnoteRepository: footnoteRepository.Object
                );

                var result = await releaseVersionService.GetDeleteDataFilePlan(
                    releaseVersionId: releaseVersion.Id,
                    fileId: file.Id
                );

                VerifyAllMocks(dataBlockService, footnoteRepository);

                var deleteDataFilePlan = result.AssertRight();

                Assert.Equal(releaseVersion.Id, deleteDataFilePlan.ReleaseId);
                Assert.Equal(subject.Id, deleteDataFilePlan.SubjectId);
                Assert.Equal(deleteDataBlockPlan, deleteDataFilePlan.DeleteDataBlockPlan);
                Assert.Equal([footnote.Id], deleteDataFilePlan.FootnoteIds);
                Assert.Null(deleteDataFilePlan.ApiDataSetVersionPlan);
                Assert.True(deleteDataFilePlan.Valid);
            }
        }

        [Theory]
        [InlineData(DataSetVersionStatus.Mapping, true)]
        [InlineData(DataSetVersionStatus.Draft, true)]
        [InlineData(DataSetVersionStatus.Published, false)]
        [InlineData(DataSetVersionStatus.Processing, true)]
        [InlineData(DataSetVersionStatus.Failed, true)]
        [InlineData(DataSetVersionStatus.Deprecated, false)]
        [InlineData(DataSetVersionStatus.Withdrawn, false)]
        [InlineData(DataSetVersionStatus.Cancelled, true)]
        public async Task FileIsLinkedToPublicApiDataSet_DataSetVersionStatusCondition_PlanValidity(
            DataSetVersionStatus dataSetVersionStatus,
            bool expectedValidValue
        )
        {
            DataSet dataSet = _dataFixture.DefaultDataSet();

            DataSetVersion dataSetVersion = _dataFixture
                .DefaultDataSetVersion()
                .WithStatus(dataSetVersionStatus)
                .WithDataSet(dataSet);

            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file)
                .WithPublicApiDataSetId(dataSet.Id)
                .WithPublicApiDataSetVersion(dataSetVersion.SemVersion());

            var contextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();

                statisticsDbContext.Subject.Add(subject);
                await statisticsDbContext.SaveChangesAsync();
            }

            var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);
            var dataBlockService = new Mock<IDataBlockService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);

            dataSetVersionService
                .Setup(service =>
                    service.GetDataSetVersion(
                        releaseFile.PublicApiDataSetId!.Value,
                        releaseFile.PublicApiDataSetVersion!,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(dataSetVersion);

            var deleteDataBlockPlan = new DeleteDataBlockPlanViewModel();
            dataBlockService
                .Setup(service => service.GetDeletePlan(releaseVersion.Id, It.Is<Subject>(s => s.Id == subject.Id)))
                .ReturnsAsync(deleteDataBlockPlan);

            var footnote = new Footnote { Id = Guid.NewGuid() };
            footnoteRepository
                .Setup(service => service.GetFootnotes(releaseVersion.Id, subject.Id))
                .ReturnsAsync([footnote]);

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: statisticsDbContext,
                    dataSetVersionService: dataSetVersionService.Object,
                    dataBlockService: dataBlockService.Object,
                    footnoteRepository: footnoteRepository.Object
                );

                var result = await releaseVersionService.GetDeleteDataFilePlan(
                    releaseVersionId: releaseVersion.Id,
                    fileId: file.Id
                );

                VerifyAllMocks(dataSetVersionService, dataBlockService, footnoteRepository);

                var deleteDataFilePlan = result.AssertRight();

                Assert.Equal(releaseVersion.Id, deleteDataFilePlan.ReleaseId);
                Assert.Equal(subject.Id, deleteDataFilePlan.SubjectId);
                Assert.Equal(deleteDataBlockPlan, deleteDataFilePlan.DeleteDataBlockPlan);
                Assert.Equal([footnote.Id], deleteDataFilePlan.FootnoteIds);
                Assert.NotNull(deleteDataFilePlan.ApiDataSetVersionPlan);
                Assert.Equal(dataSet.Id, deleteDataFilePlan.ApiDataSetVersionPlan.DataSetId);
                Assert.Equal(dataSet.Title, deleteDataFilePlan.ApiDataSetVersionPlan.DataSetTitle);
                Assert.Equal(dataSetVersion.Id, deleteDataFilePlan.ApiDataSetVersionPlan.Id);
                Assert.Equal(dataSetVersion.PublicVersion, deleteDataFilePlan.ApiDataSetVersionPlan.Version);
                Assert.Equal(dataSetVersion.Status, deleteDataFilePlan.ApiDataSetVersionPlan.Status);
                Assert.Equal(expectedValidValue, deleteDataFilePlan.ApiDataSetVersionPlan.Valid);
                Assert.Equal(expectedValidValue, deleteDataFilePlan.Valid);
            }
        }
    }

    public class RemoveDataFilesTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var contextId = Guid.NewGuid().ToString();
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();

                statisticsDbContext.Subject.Add(subject);
                await statisticsDbContext.SaveChangesAsync();
            }

            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var dataBlockService = new Mock<IDataBlockService>(Strict);
            var dataImportService = new Mock<IDataImportService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);
            var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);

            privateCacheService
                .Setup(service =>
                    service.DeleteItemAsync(new PrivateSubjectMetaCacheKey(releaseVersion.Id, subject.Id))
                )
                .Returns(Task.CompletedTask);

            dataBlockService
                .Setup(service => service.GetDeletePlan(releaseVersion.Id, It.Is<Subject>(s => s.Id == subject.Id)))
                .ReturnsAsync(new DeleteDataBlockPlanViewModel());

            dataBlockService
                .Setup(service => service.DeleteDataBlockVersions(It.IsAny<DeleteDataBlockPlanViewModel>()))
                .ReturnsAsync(Unit.Instance);

            dataImportService
                .Setup(service => service.GetImport(file.Id))
                .ReturnsAsync(new DataImport { Status = DataImportStatus.COMPLETE });

            footnoteRepository.Setup(service => service.GetFootnotes(releaseVersion.Id, subject.Id)).ReturnsAsync([]);

            releaseDataFileService
                .Setup(service => service.Delete(releaseVersion.Id, file.Id, false))
                .ReturnsAsync(Unit.Instance);

            releaseDataSetService
                .Setup(service => service.Delete(releaseVersion.Id, subject.Id, true))
                .Returns(Task.CompletedTask);

            await using (var context = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    statisticsDbContext,
                    privateCacheService: privateCacheService.Object,
                    dataBlockService: dataBlockService.Object,
                    dataImportService: dataImportService.Object,
                    footnoteRepository: footnoteRepository.Object,
                    releaseDataFileService: releaseDataFileService.Object,
                    releaseDataSetService: releaseDataSetService.Object
                );

                var result = await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: releaseVersion.Id,
                    fileId: file.Id
                );

                VerifyAllMocks(
                    privateCacheService,
                    dataBlockService,
                    dataImportService,
                    footnoteRepository,
                    releaseDataFileService,
                    releaseDataSetService
                );

                result.AssertRight();
            }
        }

        // DeleteDataBlockVersions removes the deleted data blocks' rollover review items (see DataBlockServiceTests),
        // so this checks it's given the file's data blocks to delete.
        [Fact]
        public async Task DeletesTheDataBlocksInTheSubjectsDeletePlan()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var dataBlockDeletePlan = new DeleteDataBlockPlanViewModel
            {
                ReleaseId = releaseVersion.Id,
                DependentDataBlocks = [new DependentDataBlock { Id = Guid.NewGuid(), Name = "Data block" }],
            };

            var contextId = Guid.NewGuid().ToString();
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();

                statisticsDbContext.Subject.Add(subject);
                await statisticsDbContext.SaveChangesAsync();
            }

            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var dataBlockService = new Mock<IDataBlockService>(Strict);
            var dataImportService = new Mock<IDataImportService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);
            var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);

            privateCacheService
                .Setup(service =>
                    service.DeleteItemAsync(new PrivateSubjectMetaCacheKey(releaseVersion.Id, subject.Id))
                )
                .Returns(Task.CompletedTask);

            dataBlockService
                .Setup(service => service.GetDeletePlan(releaseVersion.Id, It.Is<Subject>(s => s.Id == subject.Id)))
                .ReturnsAsync(dataBlockDeletePlan);

            dataBlockService
                .Setup(service => service.DeleteDataBlockVersions(dataBlockDeletePlan))
                .ReturnsAsync(Unit.Instance);

            dataImportService
                .Setup(service => service.GetImport(file.Id))
                .ReturnsAsync(new DataImport { Status = DataImportStatus.COMPLETE });

            footnoteRepository.Setup(service => service.GetFootnotes(releaseVersion.Id, subject.Id)).ReturnsAsync([]);

            releaseDataFileService
                .Setup(service => service.Delete(releaseVersion.Id, file.Id, false))
                .ReturnsAsync(Unit.Instance);

            releaseDataSetService
                .Setup(service => service.Delete(releaseVersion.Id, subject.Id, true))
                .Returns(Task.CompletedTask);

            await using (var context = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    statisticsDbContext,
                    privateCacheService: privateCacheService.Object,
                    dataBlockService: dataBlockService.Object,
                    dataImportService: dataImportService.Object,
                    footnoteRepository: footnoteRepository.Object,
                    releaseDataFileService: releaseDataFileService.Object,
                    releaseDataSetService: releaseDataSetService.Object
                );

                var result = await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: releaseVersion.Id,
                    fileId: file.Id
                );

                VerifyAllMocks(dataBlockService);

                result.AssertRight();
            }
        }

        [Fact]
        public async Task RemovesRolloverReviewItemsOnlyForFootnotesThatWereDeleted()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var deletedFootnote = new Footnote { Id = Guid.NewGuid(), ReleaseVersionId = releaseVersion.Id };

            // Also linked to another subject, so deleting the data set only unlinks it.
            var sharedFootnote = new Footnote { Id = Guid.NewGuid(), ReleaseVersionId = releaseVersion.Id };

            var sharedFootnoteReviewItem = new RolloverReviewItem
            {
                ReleaseVersionId = releaseVersion.Id,
                ItemType = RolloverReviewItemType.Footnote,
                ItemId = sharedFootnote.Id,
            };

            var contextId = Guid.NewGuid().ToString();
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                contentDbContext.RolloverReviewItems.AddRange(
                    new RolloverReviewItem
                    {
                        ReleaseVersionId = releaseVersion.Id,
                        ItemType = RolloverReviewItemType.Footnote,
                        ItemId = deletedFootnote.Id,
                    },
                    sharedFootnoteReviewItem
                );
                await contentDbContext.SaveChangesAsync();

                statisticsDbContext.Subject.Add(subject);
                statisticsDbContext.Footnote.AddRange(deletedFootnote, sharedFootnote);
                await statisticsDbContext.SaveChangesAsync();
            }

            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var dataBlockService = new Mock<IDataBlockService>(Strict);
            var dataImportService = new Mock<IDataImportService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);
            var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);

            privateCacheService
                .Setup(service =>
                    service.DeleteItemAsync(new PrivateSubjectMetaCacheKey(releaseVersion.Id, subject.Id))
                )
                .Returns(Task.CompletedTask);

            dataBlockService
                .Setup(service => service.GetDeletePlan(releaseVersion.Id, It.Is<Subject>(s => s.Id == subject.Id)))
                .ReturnsAsync(new DeleteDataBlockPlanViewModel());

            dataBlockService
                .Setup(service => service.DeleteDataBlockVersions(It.IsAny<DeleteDataBlockPlanViewModel>()))
                .ReturnsAsync(Unit.Instance);

            dataImportService
                .Setup(service => service.GetImport(file.Id))
                .ReturnsAsync(new DataImport { Status = DataImportStatus.COMPLETE });

            footnoteRepository
                .Setup(service => service.GetFootnotes(releaseVersion.Id, subject.Id))
                .ReturnsAsync([deletedFootnote, sharedFootnote]);

            releaseDataFileService
                .Setup(service => service.Delete(releaseVersion.Id, file.Id, false))
                .ReturnsAsync(Unit.Instance);

            releaseDataSetService
                .Setup(service => service.Delete(releaseVersion.Id, subject.Id, true))
                .Returns(async () =>
                {
                    await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
                    statisticsDbContext.Footnote.Remove(
                        await statisticsDbContext.Footnote.SingleAsync(footnote => footnote.Id == deletedFootnote.Id)
                    );
                    await statisticsDbContext.SaveChangesAsync();
                });

            await using (var context = InMemoryApplicationDbContext(contextId))
            await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    statisticsDbContext,
                    privateCacheService: privateCacheService.Object,
                    dataBlockService: dataBlockService.Object,
                    dataImportService: dataImportService.Object,
                    footnoteRepository: footnoteRepository.Object,
                    releaseDataFileService: releaseDataFileService.Object,
                    releaseDataSetService: releaseDataSetService.Object
                );

                var result = await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: releaseVersion.Id,
                    fileId: file.Id
                );

                VerifyAllMocks(releaseDataSetService);

                result.AssertRight();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                Assert.Equal(sharedFootnoteReviewItem.Id, Assert.Single(context.RolloverReviewItems).Id);
            }
        }

        [Fact]
        public async Task FileImporting()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var dataImportService = new Mock<IDataImportService>(Strict);

            dataImportService
                .Setup(service => service.GetImport(file.Id))
                .ReturnsAsync(new DataImport { Status = DataImportStatus.STAGE_1 });

            await using var context = InMemoryApplicationDbContext(contentDbContextId);
            var releaseVersionService = BuildService(context, dataImportService: dataImportService.Object);

            var result = await releaseVersionService.RemoveDataFiles(
                releaseVersionId: releaseVersion.Id,
                fileId: file.Id
            );

            VerifyAllMocks(dataImportService);

            result.AssertBadRequest(ValidationErrorMessages.CannotRemoveDataFilesUntilImportComplete);
        }

        [Fact]
        public async Task RemoveDataFiles_ImportInProgress_ReturnsExpectedValidationError()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            Subject subject = _dataFixture.DefaultSubject();

            File file = _dataFixture.DefaultFile().WithSubjectId(subject.Id).WithType(FileType.Data);

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var contentDbContextId = Guid.NewGuid().ToString();
            await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseVersions.Add(releaseVersion);
                contentDbContext.ReleaseFiles.AddRange(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var dataImportService = new Mock<IDataImportService>(Strict);

            dataImportService
                .Setup(service => service.GetImport(file.Id))
                .ReturnsAsync(new DataImport { Status = DataImportStatus.STAGE_1 });

            await using var context = InMemoryApplicationDbContext(contentDbContextId);
            var releaseVersionService = BuildService(context, dataImportService: dataImportService.Object);

            var result = await releaseVersionService.RemoveDataFiles(
                releaseVersionId: releaseVersion.Id,
                fileId: file.Id
            );

            VerifyAllMocks(dataImportService);

            result.AssertBadRequest(ValidationErrorMessages.CannotRemoveDataFilesUntilImportComplete);
        }

        [Fact]
        public async Task FileIsLinkedToInvalidPublicApiDataSet_ThrowsException()
        {
            var contextId = Guid.NewGuid().ToString();
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

            var testFixture = await RemoveDataSetTestFixture.CreateApiLinkedThrows404VersionException(
                _dataFixture,
                DataSetVersionStatus.Draft,
                statisticsDbContext,
                contentDbContext
            );

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                dataSetVersionService: testFixture.DataSetVersionService.Object,
                dataImportService: testFixture.DataImportService.Object,
                logger: testFixture.Logger.Object
            );

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: testFixture.ReleaseVersion.Id,
                    fileId: testFixture.File.Id
                )
            );

            // Verify the exception message
            Assert.Contains(
                "Failed to find the data set version expected to be linked to the release file that is being deleted",
                exception.Message
            );
        }

        [Fact]
        public async Task FileIsOriginalButAttemptedToCancelReplacement_ValidationProblem()
        {
            var contextId = Guid.NewGuid().ToString();
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

            var testFixture = await RemoveDataSetTestFixture.CreateApiLinkedToRelease(
                _dataFixture,
                DataSetVersionStatus.Published,
                statisticsDbContext,
                contentDbContext,
                replacedById: Guid.NewGuid(),
                releaseVersionPublished: false
            );

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                dataSetVersionService: testFixture.DataSetVersionService.Object,
                dataImportService: testFixture.DataImportService.Object
            );

            var result = await releaseVersionService.RemoveDataFiles(
                releaseVersionId: testFixture.ReleaseVersion.Id,
                fileId: testFixture.File.Id
            );
            var validationProblem = result.AssertBadRequestWithValidationProblem();

            validationProblem.AssertHasError(
                expectedPath: null,
                expectedCode: ValidationMessages.CannotDeleteOriginalFileOfOngoingReplacement.Code
            );
        }

        [Fact]
        public async Task FileLinkedToPublishedReleaseAndIsReplacing_ThrowsException()
        {
            var contextId = Guid.NewGuid().ToString();
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

            var testFixture = await RemoveDataSetTestFixture.CreateApiLinkedToRelease(
                _dataFixture,
                DataSetVersionStatus.Published,
                statisticsDbContext,
                contentDbContext,
                replacedById: null,
                replacingId: Guid.NewGuid(),
                releaseVersionPublished: true
            );

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                dataSetVersionService: testFixture.DataSetVersionService.Object,
                dataImportService: testFixture.DataImportService.Object
            );

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: testFixture.ReleaseVersion.Id,
                    fileId: testFixture.File.Id
                )
            );

            // Verify the exception message
            Assert.Contains(
                "A replacement file for a DRAFT release version cannot also be a PUBLISHED file.",
                exception.Message
            );
        }

        [Fact]
        public async Task FileLinkedToDraftReleaseAndPublishedPublicApiDataSet_ThrowsException()
        {
            var contextId = Guid.NewGuid().ToString();
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

            var testFixture = await RemoveDataSetTestFixture.CreateApiLinkedToRelease(
                _dataFixture,
                DataSetVersionStatus.Published,
                statisticsDbContext,
                contentDbContext,
                replacedById: null,
                replacingId: null,
                releaseVersionPublished: false
            );

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                dataSetVersionService: testFixture.DataSetVersionService.Object,
                dataImportService: testFixture.DataImportService.Object
            );

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: testFixture.ReleaseVersion.Id,
                    fileId: testFixture.File.Id
                )
            );

            // Verify the exception message
            Assert.Contains("A DRAFT release version's file cannot be linked to a PUBLISHED API.", exception.Message);
        }

        [Theory]
        [InlineData(DataSetVersionStatus.Draft, true)]
        [InlineData(DataSetVersionStatus.Mapping, true)]
        [InlineData(DataSetVersionStatus.Published, false)]
        [InlineData(DataSetVersionStatus.Withdrawn, false)]
        [InlineData(DataSetVersionStatus.Deprecated, false)]
        public async Task ValidatesApiLinkedDeletionRules_BasedOnDataSetVersionStatus(
            DataSetVersionStatus dataSetVersionStatus,
            bool expectingApiDeletion
        )
        {
            var contextId = Guid.NewGuid().ToString();
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);

            var testFixture = await RemoveDataSetTestFixture.CreateApiLinkedValidationError(
                _dataFixture,
                dataSetVersionStatus,
                statisticsDbContext,
                contentDbContext
            );
            testFixture
                .DataSetVersionService.Setup(service =>
                    service.GetDataSetVersion(
                        testFixture.ReleaseFile.PublicApiDataSetId!.Value,
                        testFixture.ReleaseFile.PublicApiDataSetVersion!,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(testFixture.TestDataSetVersion);
            var deleteDataBlockPlan = new DeleteDataBlockPlanViewModel();
            var footnote = new Footnote { Id = Guid.NewGuid() };
            testFixture
                .FootnoteRepository.Setup(service =>
                    service.GetFootnotes(testFixture.ReleaseVersion.Id, testFixture.Subject.Id)
                )
                .ReturnsAsync([footnote]);

            if (expectingApiDeletion)
            {
                testFixture.SetUpFootnotesAndDataBlocksMocks();
                testFixture.SetUpDeleteVersionMocks();
            }
            else
            {
                testFixture.SetUpDeleteDataBlockMocks(deleteDataBlockPlan);
            }

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataSetVersionService: testFixture.DataSetVersionService.Object,
                dataImportService: testFixture.DataImportService.Object,
                dataBlockService: testFixture.DataBlockService.Object,
                footnoteRepository: testFixture.FootnoteRepository.Object,
                releaseDataSetService: testFixture.ReleaseDataSetService.Object,
                privateCacheService: testFixture.PrivateCacheService.Object,
                releaseDataFileService: testFixture.ReleaseDataFileService.Object
            );

            var result = await releaseVersionService.RemoveDataFiles(
                releaseVersionId: testFixture.ReleaseVersion.Id,
                fileId: testFixture.File.Id
            );

            VerifyAllMocks(
                testFixture.DataImportService,
                testFixture.DataSetVersionService,
                testFixture.FootnoteRepository,
                testFixture.DataBlockService
            );

            result.AssertRight();
        }
    }

    public class UpdateReleaseVersionTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_dataFixture.DefaultRelease(publishedVersions: 1).Generate(1));

            var release = publication.Releases.Single();
            var releaseVersion = release.Versions.Single();

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);

            const string newLabel = "initial";
            var newReleaseSlug = $"{release.Slug}-{newLabel}";
            var newReleaseTitle = $"{release.Title} {newLabel}";

            dataSetVersionService
                .Setup(service =>
                    service.UpdateVersionsForReleaseVersion(
                        releaseVersion.Id,
                        newReleaseSlug,
                        newReleaseTitle,
                        It.IsAny<CancellationToken>()
                    )
                )
                .Returns(Task.CompletedTask);

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            var updatedType = EnumUtil
                .GetEnums<ReleaseType>()
                .Except([releaseVersion.Type, ReleaseType.ExperimentalStatistics])
                .First();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    dataSetVersionService: dataSetVersionService.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Type = updatedType,
                        Year = release.Year,
                        TimePeriodCoverage = release.TimePeriodCoverage,
                        Label = newLabel,
                        PublishingOrganisations = [],
                    }
                );

                VerifyAllMocks(dataSetVersionService, userPreReleaseRoleRepository);

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedOrganisationIds: null,
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var viewModel = result.AssertRight();

                Assert.Equal(releaseVersion.Release.Publication.Id, viewModel.PublicationId);
                Assert.Equal(releaseVersion.NextReleaseDate, viewModel.NextReleaseDate);
                Assert.Equal(updatedType, viewModel.Type);
                Assert.Equal(release.Year, viewModel.Year);
                Assert.Equal(release.YearTitle, viewModel.YearTitle);
                Assert.Equal(release.TimePeriodCoverage, viewModel.TimePeriodCoverage);
                Assert.Equal(newReleaseSlug, viewModel.Slug);
                Assert.Equal(newReleaseTitle, viewModel.Title);
                Assert.Equal(newLabel, viewModel.Label);
                Assert.Equal(releaseVersion.Version, viewModel.Version);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.Release)
                    .Include(rv => rv.ReleaseStatuses)
                    .Include(rv => rv.PublishingOrganisations)
                    .SingleAsync(rv => rv.Id == releaseVersion.Id);

                var actualRelease = actualReleaseVersion.Release;

                Assert.Equal(publication.Id, actualRelease.PublicationId);
                Assert.Equal(release.Year, actualRelease.Year);
                Assert.Equal(release.TimePeriodCoverage, actualRelease.TimePeriodCoverage);
                Assert.Equal(newReleaseSlug, actualRelease.Slug);

                Assert.Equal(releaseVersion.NextReleaseDate, actualReleaseVersion.NextReleaseDate);
                Assert.Equal(updatedType, actualReleaseVersion.Type);

                Assert.Empty(actualReleaseVersion.ReleaseStatuses);
                Assert.Empty(actualReleaseVersion.PublishingOrganisations);
            }
        }

        [Fact]
        public async Task WhenPublishingOrganisationsHasValidationErrors_ReturnsValidationErrors()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases([_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            var releaseVersion = publication.Releases[0].Versions[0];

            ErrorViewModel[] expectedValidationErrors =
            [
                new() { Message = "Validation error 1" },
                new() { Message = "Validation error 2" },
            ];

            _organisationsValidator.WhereHasValidationErrors(expectedValidationErrors);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(contentDbContext: context);

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Type = releaseVersion.Type,
                        Year = releaseVersion.Release.Year,
                        TimePeriodCoverage = releaseVersion.Release.TimePeriodCoverage,
                        PublishingOrganisations = [Guid.NewGuid(), Guid.NewGuid()],
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var validationProblem = result.AssertBadRequestWithValidationProblem();
                validationProblem.AssertHasErrors([.. expectedValidationErrors]);
            }
        }

        [Fact]
        public async Task GivenReleaseVersionHasPublishingOrganisations_WhenRequestHasPublishingOrganisations_UpdatesOrganisations()
        {
            var updatedOrganisations = _dataFixture.DefaultOrganisation().GenerateArray(2);
            var updatedOrganisationIds = updatedOrganisations.Select(o => o.Id).ToArray();

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                [
                                    _dataFixture
                                        .DefaultReleaseVersion()
                                        .WithPublishingOrganisations(_dataFixture.DefaultOrganisation().Generate(2)),
                                ]
                            ),
                    ]
                );

            var releaseVersion = publication.Releases[0].Versions[0];

            _organisationsValidator.WhereHasOrganisations(updatedOrganisations);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Organisations.AddRange(updatedOrganisations);
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);
            dataSetVersionService
                .Setup(service =>
                    service.UpdateVersionsForReleaseVersion(
                        releaseVersion.Id,
                        releaseVersion.Release.Slug,
                        releaseVersion.Release.Title,
                        It.IsAny<CancellationToken>()
                    )
                )
                .Returns(Task.CompletedTask);

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    dataSetVersionService: dataSetVersionService.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Type = releaseVersion.Type,
                        Year = releaseVersion.Release.Year,
                        TimePeriodCoverage = releaseVersion.Release.TimePeriodCoverage,
                        PublishingOrganisations = updatedOrganisationIds,
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedOrganisationIds: updatedOrganisationIds,
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var viewModel = result.AssertRight();

                Assert.Equal(updatedOrganisations.Length, viewModel.PublishingOrganisations.Count);
                Assert.All(updatedOrganisations, expectedOrganisation =>
                    Assert.Contains(viewModel.PublishingOrganisations, ovm => expectedOrganisation.Id == ovm.Id)
                );
            }

            VerifyAllMocks(userPreReleaseRoleRepository, dataSetVersionService);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.PublishingOrganisations)
                    .FirstAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Equal(updatedOrganisations.Length, actualReleaseVersion.PublishingOrganisations.Count);
                Assert.All(updatedOrganisations, expectedOrganisation =>
                    Assert.Contains(actualReleaseVersion.PublishingOrganisations, o => expectedOrganisation.Id == o.Id)
                );
            }
        }

        [Fact]
        public async Task GivenReleaseVersionHasNoPublishingOrganisations_WhenRequestHasPublishingOrganisations_UpdatesOrganisations()
        {
            var updatedOrganisations = _dataFixture.DefaultOrganisation().GenerateArray(2);
            var updatedOrganisationIds = updatedOrganisations.Select(o => o.Id).ToArray();

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases([_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            var releaseVersion = publication.Releases[0].Versions[0];

            _organisationsValidator.WhereHasOrganisations(updatedOrganisations);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Organisations.AddRange(updatedOrganisations);
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);
            dataSetVersionService
                .Setup(service =>
                    service.UpdateVersionsForReleaseVersion(
                        releaseVersion.Id,
                        releaseVersion.Release.Slug,
                        releaseVersion.Release.Title,
                        It.IsAny<CancellationToken>()
                    )
                )
                .Returns(Task.CompletedTask);

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    dataSetVersionService: dataSetVersionService.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Type = releaseVersion.Type,
                        Year = releaseVersion.Release.Year,
                        TimePeriodCoverage = releaseVersion.Release.TimePeriodCoverage,
                        PublishingOrganisations = updatedOrganisationIds,
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedOrganisationIds: updatedOrganisationIds,
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var viewModel = result.AssertRight();

                Assert.Equal(updatedOrganisations.Length, viewModel.PublishingOrganisations.Count);
                Assert.All(updatedOrganisations, expectedOrganisation =>
                    Assert.Contains(viewModel.PublishingOrganisations, ovm => expectedOrganisation.Id == ovm.Id)
                );
            }

            VerifyAllMocks(dataSetVersionService, userPreReleaseRoleRepository);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.PublishingOrganisations)
                    .FirstAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Equal(updatedOrganisations.Length, actualReleaseVersion.PublishingOrganisations.Count);
                Assert.All(updatedOrganisations, expectedOrganisation =>
                    Assert.Contains(actualReleaseVersion.PublishingOrganisations, o => expectedOrganisation.Id == o.Id)
                );
            }
        }

        [Fact]
        public async Task GivenReleaseVersionHasPublishingOrganisations_WhenRequestHasNoPublishingOrganisations_RemovesOrganisations()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                [
                                    _dataFixture
                                        .DefaultReleaseVersion()
                                        .WithPublishingOrganisations(_dataFixture.DefaultOrganisation().Generate(2)),
                                ]
                            ),
                    ]
                );

            var releaseVersion = publication.Releases[0].Versions[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);
            dataSetVersionService
                .Setup(service =>
                    service.UpdateVersionsForReleaseVersion(
                        releaseVersion.Id,
                        releaseVersion.Release.Slug,
                        releaseVersion.Release.Title,
                        It.IsAny<CancellationToken>()
                    )
                )
                .Returns(Task.CompletedTask);

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    dataSetVersionService: dataSetVersionService.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Type = releaseVersion.Type,
                        Year = releaseVersion.Release.Year,
                        TimePeriodCoverage = releaseVersion.Release.TimePeriodCoverage,
                        PublishingOrganisations = [],
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedOrganisationIds: null,
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var viewModel = result.AssertRight();

                Assert.Empty(viewModel.PublishingOrganisations);
            }

            VerifyAllMocks(userPreReleaseRoleRepository, dataSetVersionService);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.PublishingOrganisations)
                    .FirstAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Empty(actualReleaseVersion.PublishingOrganisations);
            }
        }

        [Fact]
        public async Task FailsNonUniqueSlug()
        {
            Publication publication = _dataFixture.DefaultPublication();

            var (release, otherRelease) = _dataFixture
                .DefaultRelease(publishedVersions: 0, draftVersion: true)
                .WithPublication(publication)
                .Generate(2)
                .ToTuple2();

            var releaseVersion = release.Versions.Single();

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var expectedUpdatedReleaseSlug = NamingUtils.CreateReleaseSlug(
                    year: otherRelease.Year,
                    timePeriodCoverage: otherRelease.TimePeriodCoverage,
                    label: null
                );

                var releaseSlugValidator = new ReleaseSlugValidatorMockBuilder().SetValidationToFail(
                    validationErrorMessage: ValidationErrorMessages.SlugNotUnique,
                    releaseSlug: expectedUpdatedReleaseSlug,
                    publicationId: publication.Id,
                    releaseId: releaseVersion.ReleaseId
                );

                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    releaseSlugValidator: releaseSlugValidator.Build()
                );

                var result = await releaseVersionService.UpdateReleaseVersion(
                    releaseVersion.Id,
                    new ReleaseVersionUpdateRequest
                    {
                        Year = otherRelease.Year,
                        TimePeriodCoverage = otherRelease.TimePeriodCoverage,
                        Type = releaseVersion.Type,
                    }
                );

                result.AssertBadRequest(ValidationErrorMessages.SlugNotUnique);
            }
        }

        [Fact]
        public async Task GivenReleaseVersionExists_AndIsFirstVersion_NewReleaseSlugIsValidated()
        {
            Release release = _dataFixture
                .DefaultRelease(publishedVersions: 0, draftVersion: true)
                .WithPublication(_dataFixture.DefaultPublication());

            await using var context = InMemoryApplicationDbContext(Guid.NewGuid().ToString());
            context.Releases.Add(release);
            await context.SaveChangesAsync();

            var dataSetVersionService = new DataSetVersionServiceMockBuilder();
            var releaseSlugValidator = new ReleaseSlugValidatorMockBuilder();
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            var sut = BuildService(
                context,
                dataSetVersionService: dataSetVersionService.Build(),
                releaseSlugValidator: releaseSlugValidator.Build(),
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
            );

            var newLabel = "initial";

            var request = new ReleaseVersionUpdateRequest
            {
                Year = release.Year,
                TimePeriodCoverage = release.TimePeriodCoverage,
                Label = newLabel,
                Type = ReleaseType.OfficialStatistics,
            };

            // ACT
            await sut.UpdateReleaseVersion(release.Versions[0].Id, request);

            // ASSERT
            var expectedNewReleaseSlug = NamingUtils.CreateReleaseSlug(
                year: release.Year,
                timePeriodCoverage: release.TimePeriodCoverage,
                label: newLabel
            );

            releaseSlugValidator.Assert.ValidateNewSlugWasCalled(
                expectedNewReleaseSlug: expectedNewReleaseSlug,
                expectedPublicationId: release.PublicationId,
                expectedReleaseId: release.Id
            );

            VerifyAllMocks(userPreReleaseRoleRepository);
        }
    }

    public class GetReleaseTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                [
                                    _dataFixture
                                        .DefaultReleaseVersion()
                                        .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                                        .WithPublished(DateTimeOffset.UtcNow)
                                        .WithPublishedDisplayDate(DateTimeOffset.UtcNow)
                                        .WithPublishScheduled(DateTimeOffset.UtcNow)
                                        .WithPublishingOrganisations(_dataFixture.DefaultOrganisation().Generate(2))
                                        .WithReleaseStatuses(_dataFixture.DefaultReleaseStatus().Generate(2)),
                                ]
                            ),
                    ]
                );

            var releaseVersion = publication.Releases[0].Versions[0];

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(releaseVersion.Id);

                var viewModel = result.AssertRight();

                Assert.Equal(releaseVersion.Id, viewModel.Id);
                Assert.Equal(releaseVersion.Release.Title, viewModel.Title);
                Assert.Equal(releaseVersion.Release.Year, viewModel.Year);
                Assert.Equal(releaseVersion.Release.YearTitle, viewModel.YearTitle);
                Assert.Equal(releaseVersion.Release.Label, viewModel.Label);
                Assert.Equal(releaseVersion.Version, viewModel.Version);
                Assert.Equal(releaseVersion.Release.Slug, viewModel.Slug);
                Assert.Equal(releaseVersion.Release.Publication.Id, viewModel.PublicationId);
                Assert.Equal(releaseVersion.Release.Publication.Title, viewModel.PublicationTitle);
                Assert.Equal(releaseVersion.Release.Publication.Slug, viewModel.PublicationSlug);
                Assert.Equal(releaseVersion.ApprovalStatus, viewModel.ApprovalStatus);
                Assert.Equal(releaseVersion.LatestInternalReleaseNote, viewModel.LatestInternalReleaseNote);
                Assert.Equal(releaseVersion.PublishScheduled?.ToUkDateOnly(), viewModel.PublishScheduled);
                Assert.Equal(releaseVersion.PublishedDisplayDate, viewModel.Published);
                Assert.Equal(releaseVersion.PreReleaseAccessList, viewModel.PreReleaseAccessList);
                Assert.Equal(releaseVersion.NextReleaseDate, viewModel.NextReleaseDate);
                Assert.Equal(releaseVersion.Type, viewModel.Type);
                Assert.Equal(releaseVersion.Release.TimePeriodCoverage, viewModel.TimePeriodCoverage);
                Assert.Equal(releaseVersion.NotifySubscribers, viewModel.NotifySubscribers);
                Assert.Equal(releaseVersion.UpdatePublishedDisplayDate, viewModel.UpdatePublishedDisplayDate);

                Assert.Equal(releaseVersion.PublishingOrganisations.Count, viewModel.PublishingOrganisations.Count);
                Assert.All(releaseVersion.PublishingOrganisations, (expectedOrganisation, index) =>
                {
                    var actualOrganisation = viewModel.PublishingOrganisations[index];
                    Assert.Equal(expectedOrganisation.Id, actualOrganisation.Id);
                    Assert.Equal(expectedOrganisation.Title, actualOrganisation.Title);
                    Assert.Equal(expectedOrganisation.Url, actualOrganisation.Url);
                });

                Assert.Null(viewModel.PreviousVersionId);
                Assert.True(viewModel.LatestRelease);
                Assert.True(viewModel.Live);
                Assert.False(viewModel.Amendment);
                Assert.False(viewModel.PreReleaseUsersOrInvitesAdded);
                Assert.Null(viewModel.RolloverSourceReleaseLabel);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task Success_RolloverSourceReleaseLabel()
        {
            Release sourceRelease = _dataFixture
                .DefaultRelease()
                .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                .WithYear(2023)
                .WithLabel("Interim");

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithRolloverSourceRelease(sourceRelease)
                            .WithVersions(_ =>
                                [
                                    _dataFixture
                                        .DefaultReleaseVersion()
                                        .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                                        .WithPublished(DateTimeOffset.UtcNow)
                                        .WithPublishedDisplayDate(DateTimeOffset.UtcNow)
                                        .WithPublishScheduled(DateTimeOffset.UtcNow),
                                ]
                            ),
                    ]
                );

            var releaseVersion = publication.Releases[0].Versions[0];

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Releases.Add(sourceRelease);
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(releaseVersion.Id);

                var viewModel = result.AssertRight();

                Assert.Equal(sourceRelease.Title, viewModel.RolloverSourceReleaseLabel);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task WhenPublishingOrganisationsExist_ReturnsDepartmentForEducationFirstThenOthersOrderedByTitle()
        {
            var publishingOrganisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle(Organisation.DepartmentForEducationTitle))
                .ForIndex(2, s => s.SetTitle("Organisation A"))
                .ForIndex(3, s => s.SetTitle("Organisation B"))
                .Generate(4);

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                [
                                    _dataFixture
                                        .DefaultReleaseVersion()
                                        .WithPublishingOrganisations(publishingOrganisations),
                                ]
                            ),
                    ]
                );

            var releaseVersion = publication.Releases[0].Versions[0];

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(releaseVersion.Id);

                var viewModel = result.AssertRight();

                string[] expectedTitles =
                [
                    Organisation.DepartmentForEducationTitle,
                    "Organisation A",
                    "Organisation B",
                    "Organisation C",
                ];

                Assert.Equal(expectedTitles, viewModel.PublishingOrganisations.Select(o => o.Title));
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task WithPreReleaseInviteForPendingUserInvite()
        {
            UserPreReleaseRole preReleaseUserRole = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUserWithPendingInvite())
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                );

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(preReleaseUserRole.ReleaseVersion);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, preReleaseUserRole);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(preReleaseUserRole.ReleaseVersionId);

                var viewModel = result.AssertRight();
                Assert.True(viewModel.PreReleaseUsersOrInvitesAdded);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task WithPreReleaseInviteForActiveUser()
        {
            UserPreReleaseRole preReleaseUserRole = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUser())
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                );

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(preReleaseUserRole.ReleaseVersion);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, preReleaseUserRole);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(preReleaseUserRole.ReleaseVersionId);

                var viewModel = result.AssertRight();
                Assert.True(viewModel.PreReleaseUsersOrInvitesAdded);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task NotLatestPublishedRelease()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases([_dataFixture.DefaultRelease(publishedVersions: 2)]);

            var notLatestReleaseVersion = publication.Releases[0].Versions[0];

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );
                var result = await releaseVersionService.GetRelease(notLatestReleaseVersion.Id);

                var viewModel = result.AssertRight();

                Assert.Equal(notLatestReleaseVersion.Id, viewModel.Id);
                Assert.False(viewModel.LatestRelease);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }

        [Fact]
        public async Task NoLatestInternalReleaseNote()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases([_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await context.AddRangeAsync(publication);
                await context.SaveChangesAsync();
            }

            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    context,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.GetRelease(publication.Releases[0].Versions[0].Id);

                var releaseViewModel = result.AssertRight();
                Assert.Null(releaseViewModel.LatestInternalReleaseNote);
            }

            VerifyAllMocks(userPreReleaseRoleRepository);
        }
    }

    public class GetLatestPublishedReleaseTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(context);

                var result = await releaseVersionService.GetLatestPublishedRelease(publication.Id);
                var latestIdTitleViewModel = result.AssertRight();

                Assert.NotNull(latestIdTitleViewModel);
                Assert.Equal(publication.Releases[0].Versions[0].Id, latestIdTitleViewModel.Id);
                Assert.Equal(publication.Releases[0].Title, latestIdTitleViewModel.Title);
            }
        }

        [Fact]
        public async Task NoPublishedRelease()
        {
            Publication publication = _dataFixture.DefaultPublication();

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(context);

                var result = await releaseVersionService.GetLatestPublishedRelease(publication.Id);
                result.AssertNotFound();
            }
        }
    }

    public class GetDeleteReleaseVersionPlanTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task Success()
        {
            ReleaseVersion releaseVersionBeingDeleted = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            // This is just another unrelated Release Version that should not be affected.
            ReleaseVersion releaseVersionNotBeingDeleted = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease());

            var methodology1ScheduledWithRelease1 = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                ScheduledWithReleaseVersionId = releaseVersionBeingDeleted.Id,
                AlternativeTitle = "Methodology 1 with alternative title",
                Methodology = new Methodology { OwningPublicationTitle = "Methodology 1 owned Publication title" },
            };

            var methodology2ScheduledWithRelease1 = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                ScheduledWithReleaseVersionId = releaseVersionBeingDeleted.Id,
                Methodology = new Methodology { OwningPublicationTitle = "Methodology 2 with owned Publication title" },
            };

            var methodologyScheduledWithRelease2 = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                ScheduledWithReleaseVersionId = releaseVersionNotBeingDeleted.Id,
            };

            var methodologyNotScheduled = new MethodologyVersion { Id = Guid.NewGuid() };

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.AddRange(releaseVersionBeingDeleted, releaseVersionNotBeingDeleted);
                context.MethodologyVersions.AddRange(
                    methodology1ScheduledWithRelease1,
                    methodology2ScheduledWithRelease1,
                    methodologyScheduledWithRelease2,
                    methodologyNotScheduled
                );
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(context);

                var result = await releaseVersionService.GetDeleteReleaseVersionPlan(releaseVersionBeingDeleted.Id);

                var plan = result.AssertRight();

                // Assert that only the 2 Methodologies that were scheduled with the Release being deleted are flagged
                // up in the Plan.
                Assert.Equal(2, plan.ScheduledMethodologies.Count);
                var methodology1 = plan.ScheduledMethodologies.Single(m =>
                    m.Id == methodology1ScheduledWithRelease1.Id
                );
                var methodology2 = plan.ScheduledMethodologies.Single(m =>
                    m.Id == methodology2ScheduledWithRelease1.Id
                );

                Assert.Equal("Methodology 1 with alternative title", methodology1.Title);
                Assert.Equal("Methodology 2 with owned Publication title", methodology2.Title);
            }
        }
    }

    public class DeleteReleaseVersionTests : ReleaseVersionServiceTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Success(bool isAmendment)
        {
            // Arrange
            Release release = _dataFixture
                .DefaultRelease()
                .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()));

            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(release)
                .WithVersion(isAmendment ? 0 : 1);
            ReleaseVersion anotherReleaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease().WithPublication(release.Publication))
                .WithVersion(0);

            var statisticsReleaseVersion = new StatsReleaseVersion
            {
                Id = releaseVersion.Id,
                PublicationId = releaseVersion.Publication.Id,
            };

            var permalink = new Permalink { Id = Guid.NewGuid(), ReleaseVersionId = releaseVersion.Id };

            // This Permalink should not be removed as it is for another ReleaseVersion.
            var anotherPermalink = new Permalink { Id = Guid.NewGuid(), ReleaseVersionId = anotherReleaseVersion.Id };

            // This Methodology is scheduled to go out with the Release being deleted.
            var methodologyScheduledWithRelease = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                PublishingStrategy = MethodologyPublishingStrategy.WithRelease,
                ScheduledWithReleaseVersionId = releaseVersion.Id,
                Methodology = new Methodology { OwningPublicationTitle = "Methodology scheduled with this Release" },
            };

            // This Methodology has nothing to do with the Release being deleted.
            var methodologyScheduledWithAnotherRelease = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                PublishingStrategy = MethodologyPublishingStrategy.WithRelease,
                ScheduledWithReleaseVersionId = Guid.NewGuid(),
                Methodology = new Methodology { OwningPublicationTitle = "Methodology scheduled with another Release" },
            };

            var userPreReleaseRoles = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUser())
                .ForIndex(0, s => s.SetReleaseVersion(releaseVersion))
                // This one should not be removed as it is for another ReleaseVersion.
                .ForIndex(1, s => s.SetReleaseVersion(anotherReleaseVersion))
                .GenerateList(2);

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.AddRange(releaseVersion, anotherReleaseVersion);
                context.MethodologyVersions.AddRange(
                    methodologyScheduledWithRelease,
                    methodologyScheduledWithAnotherRelease
                );
                context.Permalinks.AddRange(permalink, anotherPermalink);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryStatisticsDbContext(contextId))
            {
                context.ReleaseVersion.AddRange(statisticsReleaseVersion);
                await context.SaveChangesAsync();
            }

            var releaseDataFilesService = new Mock<IReleaseDataFileService>(Strict);
            var releaseFileService = new Mock<IReleaseFileService>(Strict);
            var dataSetUploadRepository = new Mock<IDataSetUploadRepository>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);
            var releasePublishingStatusRepository = new Mock<IReleasePublishingStatusRepository>(Strict);
            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var publicBlobStorageService = new Mock<IPublicBlobStorageService>(Strict);
            var processorClient = new Mock<IProcessorClient>(Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);

            var forceDeleteRelatedData = false;

            releaseDataFilesService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            releaseFileService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            dataSetUploadRepository
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Unit.Instance);

            IReadOnlyDictionary<Guid, IStorageDataSet> dataSets = new Dictionary<Guid, IStorageDataSet>();

            releaseDataSetService.Setup(mock => mock.ResolveAll(releaseVersion.Id)).ReturnsAsync(dataSets);

            releaseDataSetService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData))
                .Callback(() =>
                    releaseDataFilesService.Verify(
                        mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                        Times.Once
                    )
                )
                .Returns(Task.CompletedTask);

            releasePublishingStatusRepository
                .Setup(mock => mock.RemovePublisherReleaseStatuses(new List<Guid> { releaseVersion.Id }))
                .Returns(Task.CompletedTask);

            privateCacheService
                .Setup(mock =>
                    mock.DeleteCacheFolderAsync(
                        ItIs.DeepEqualTo(new PrivateReleaseContentFolderCacheKey(releaseVersion.Id))
                    )
                )
                .Returns(Task.CompletedTask);

            // Only the snapshots of the deleted ReleaseVersion's Permalink are expected to be deleted.
            // As this is a Strict mock, deleting the snapshots of any other Permalink would fail the test.
            publicBlobStorageService
                .Setup(mock => mock.DeleteBlob(BlobContainers.PermalinkSnapshots, $"{permalink.Id}.json.zst"))
                .Returns(Task.CompletedTask);

            publicBlobStorageService
                .Setup(mock => mock.DeleteBlob(BlobContainers.PermalinkSnapshots, $"{permalink.Id}.csv.zst"))
                .Returns(Task.CompletedTask);

            if (!releaseVersion.Amendment)
            {
                publicBlobStorageService
                    .Setup(mock => mock.DeleteBlobs(BlobContainers.PublicReleaseFiles, $"{releaseVersion.Id}/", null))
                    .Returns(Task.CompletedTask);
            }

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeleteRelatedData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(Unit.Instance);

            userPreReleaseRoleRepository.SetupQuery(
                ResourceRoleFilter.All,
                [userPreReleaseRoles[0], userPreReleaseRoles[1]]
            );
            userPreReleaseRoleRepository
                .Setup(mock => mock.RemoveMany(ListOf(userPreReleaseRoles[0]), default))
                .Returns(Task.CompletedTask);

            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: statisticsDbContext,
                    releaseDataFileService: releaseDataFilesService.Object,
                    releaseFileService: releaseFileService.Object,
                    dataSetUploadRepository: dataSetUploadRepository.Object,
                    releaseDataSetService: releaseDataSetService.Object,
                    releasePublishingStatusRepository: releasePublishingStatusRepository.Object,
                    privateCacheService: privateCacheService.Object,
                    publicBlobStorageService: publicBlobStorageService.Object,
                    processorClient: processorClient.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                // Act
                var result = await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id);

                // Assert
                releaseDataFilesService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                    Times.Once
                );

                releaseFileService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                    Times.Once
                );

                dataSetUploadRepository.Verify(mock => mock.DeleteAll(releaseVersion.Id, default), Times.Once);

                releaseDataSetService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData),
                    Times.Once
                );

                // This ReleaseVersion is a Draft, so verifying the Strict releasePublishingStatusRepository
                // asserts that its Azure Storage ReleaseStatus entries are removed regardless of it never
                // having been Approved - entries outlive that status when a ReleaseVersion is un-approved.
                VerifyAllMocks(
                    privateCacheService,
                    publicBlobStorageService,
                    releaseDataFilesService,
                    releaseFileService,
                    dataSetUploadRepository,
                    processorClient,
                    releasePublishingStatusRepository,
                    userPreReleaseRoleRepository
                );

                result.AssertRight();

                if (isAmendment)
                {
                    // assert that hard-deleted entities no longer exist
                    var hardDeletedRelease = await contentDbContext
                        .ReleaseVersions.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(rv => rv.Id == releaseVersion.Id);

                    Assert.Null(hardDeletedRelease);
                    Assert.Empty(contentDbContext.DataSetUploads);
                }
                else
                {
                    // assert that soft-deleted entities are no longer discoverable by default
                    var softDeletedRelease = await contentDbContext.ReleaseVersions.FirstOrDefaultAsync(rv =>
                        rv.Id == releaseVersion.Id
                    );

                    Assert.Null(softDeletedRelease);

                    // assert that soft-deleted entities do not appear via references from other entities by default
                    var publicationWithoutDeletedRelease = await contentDbContext
                        .Publications.Include(p => p.ReleaseVersions)
                        .AsNoTracking()
                        .FirstAsync(p => p.Id == releaseVersion.Release.PublicationId);

                    Assert.Single(publicationWithoutDeletedRelease.ReleaseVersions);
                    Assert.Equal(anotherReleaseVersion.Id, publicationWithoutDeletedRelease.ReleaseVersions[0].Id);

                    // assert that soft-deleted entities have had their soft-deleted flag set to true
                    var updatedRelease = await contentDbContext
                        .ReleaseVersions.IgnoreQueryFilters()
                        .FirstAsync(rv => rv.Id == releaseVersion.Id);

                    Assert.True(updatedRelease.SoftDeleted);

                    // assert that soft-deleted entities appear via references from other entities when explicitly searched for
                    var publicationWithDeletedRelease = await contentDbContext
                        .Publications.Include(p => p.ReleaseVersions)
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .FirstAsync(p => p.Id == releaseVersion.Release.PublicationId);

                    Assert.Equal(2, publicationWithDeletedRelease.ReleaseVersions.Count);
                    Assert.Equal(updatedRelease.Id, publicationWithDeletedRelease.ReleaseVersions[0].Id);
                    Assert.Equal(anotherReleaseVersion.Id, publicationWithDeletedRelease.ReleaseVersions[1].Id);
                    Assert.True(publicationWithDeletedRelease.ReleaseVersions[0].SoftDeleted);
                    Assert.False(publicationWithDeletedRelease.ReleaseVersions[1].SoftDeleted);
                }

                // Assert that the Permalinks belonging to the deleted ReleaseVersion have been removed, and
                // that Permalinks belonging to other ReleaseVersions are unaffected
                var remainingPermalink = Assert.Single(contentDbContext.Permalinks);
                Assert.Equal(anotherPermalink.Id, remainingPermalink.Id);

                // Assert that Methodologies that were scheduled to go out with this Release are no longer scheduled
                // to do so
                var retrievedMethodologyVersion = await contentDbContext.MethodologyVersions.SingleAsync(m =>
                    m.Id == methodologyScheduledWithRelease.Id
                );
                Assert.True(retrievedMethodologyVersion.ScheduledForPublishingImmediately);
                Assert.Null(retrievedMethodologyVersion.ScheduledWithReleaseVersionId);
                Assert.Equal(MethodologyApprovalStatus.Draft, retrievedMethodologyVersion.Status);
                Assert.InRange(
                    DateTime.UtcNow.Subtract(retrievedMethodologyVersion.Updated!.Value).Milliseconds,
                    0,
                    1500
                );

                // Assert that Methodologies that were scheduled to go out with other Releases remain unaffected
                var unrelatedMethodology = await contentDbContext.MethodologyVersions.SingleAsync(m =>
                    m.Id == methodologyScheduledWithAnotherRelease.Id
                );
                Assert.True(unrelatedMethodology.ScheduledForPublishingWithRelease);
                Assert.Equal(
                    methodologyScheduledWithAnotherRelease.ScheduledWithReleaseVersionId,
                    unrelatedMethodology.ScheduledWithReleaseVersionId
                );

                // We don't expect the Statistics ReleaseVersion to be deleted at this point, whether the
                // Content ReleaseVersion is a draft or not. This needs to remain until the stored procedure
                // that removes soft-deleted Subjects related to this ReleaseVersion is run.
                Assert.NotNull(
                    await statisticsDbContext.ReleaseVersion.SingleOrDefaultAsync(rv =>
                        rv.Id == statisticsReleaseVersion.Id
                    )
                );
            }
        }

        [Fact]
        public async Task Success_ReleaseIsRetainedWhileASoftDeletedVersionStillReferencesIt()
        {
            Release release = _dataFixture
                .DefaultRelease()
                .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()));

            // Version 0 is not an Amendment, so deleting it hard-deletes it.
            ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(release).WithVersion(0);

            // A cancelled amendment of the same Release. It is soft-deleted, so it is invisible to any
            // query that does not ignore query filters - including the one that decides whether the Release
            // still has any versions left.
            ReleaseVersion cancelledAmendment = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(release)
                .WithVersion(1);
            cancelledAmendment.SoftDeleted = true;

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.AddRange(releaseVersion, cancelledAmendment);
                await context.SaveChangesAsync();
            }

            var releaseDataFilesService = new Mock<IReleaseDataFileService>(Strict);
            var releaseFileService = new Mock<IReleaseFileService>(Strict);
            var dataSetUploadRepository = new Mock<IDataSetUploadRepository>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);
            var releasePublishingStatusRepository = new Mock<IReleasePublishingStatusRepository>(Strict);
            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var publicBlobStorageService = new Mock<IPublicBlobStorageService>(Strict);
            var processorClient = new Mock<IProcessorClient>(Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);

            const bool forceDeleteRelatedData = false;

            releaseDataFilesService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            releaseFileService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            dataSetUploadRepository
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Unit.Instance);

            IReadOnlyDictionary<Guid, IStorageDataSet> dataSets = new Dictionary<Guid, IStorageDataSet>();

            releaseDataSetService.Setup(mock => mock.ResolveAll(releaseVersion.Id)).ReturnsAsync(dataSets);

            releaseDataSetService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData))
                .Callback(() =>
                    releaseDataFilesService.Verify(
                        mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                        Times.Once
                    )
                )
                .Returns(Task.CompletedTask);

            releasePublishingStatusRepository
                .Setup(mock => mock.RemovePublisherReleaseStatuses(new List<Guid> { releaseVersion.Id }))
                .Returns(Task.CompletedTask);

            privateCacheService
                .Setup(mock =>
                    mock.DeleteCacheFolderAsync(
                        ItIs.DeepEqualTo(new PrivateReleaseContentFolderCacheKey(releaseVersion.Id))
                    )
                )
                .Returns(Task.CompletedTask);

            publicBlobStorageService
                .Setup(mock => mock.DeleteBlobs(BlobContainers.PublicReleaseFiles, $"{releaseVersion.Id}/", null))
                .Returns(Task.CompletedTask);

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeleteRelatedData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(Unit.Instance);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.All, []);
            userPreReleaseRoleRepository
                .Setup(mock => mock.RemoveMany(It.IsAny<List<UserPreReleaseRole>>(), default))
                .Returns(Task.CompletedTask);

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: InMemoryStatisticsDbContext(contextId),
                    releaseDataFileService: releaseDataFilesService.Object,
                    releaseFileService: releaseFileService.Object,
                    dataSetUploadRepository: dataSetUploadRepository.Object,
                    releaseDataSetService: releaseDataSetService.Object,
                    releasePublishingStatusRepository: releasePublishingStatusRepository.Object,
                    privateCacheService: privateCacheService.Object,
                    publicBlobStorageService: publicBlobStorageService.Object,
                    processorClient: processorClient.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id);

                result.AssertRight();
            }

            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            {
                // The deleted ReleaseVersion is gone
                Assert.Null(
                    await contentDbContext
                        .ReleaseVersions.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(rv => rv.Id == releaseVersion.Id)
                );

                // The Release survives, because removing it would cascade into the soft-deleted amendment
                // and take it away without any of its own clean-up having been done
                Assert.NotNull(await contentDbContext.Releases.SingleOrDefaultAsync(r => r.Id == release.Id));

                Assert.NotNull(
                    await contentDbContext
                        .ReleaseVersions.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(rv => rv.Id == cancelledAmendment.Id)
                );
            }
        }

        [Fact]
        public async Task Success_DeletesPermalinksOfSubjectsOrphanedByTheDeletion()
        {
            Release release = _dataFixture
                .DefaultRelease()
                .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()));

            ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(release).WithVersion(0);

            ReleaseVersion survivingReleaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease().WithPublication(release.Publication))
                .WithVersion(0);

            // Attached to the ReleaseVersion being deleted and to no other, so the deletion orphans it.
            var orphanedSubjectId = Guid.NewGuid();

            // Attached to the ReleaseVersion being deleted and to one that survives it, so it lives on.
            var sharedSubjectId = Guid.NewGuid();

            // A Permalink carried over from the legacy storage, which holds no ReleaseVersion at all and so
            // is only reachable through its Subject.
            var legacyPermalink = new Permalink
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = null,
                SubjectId = orphanedSubjectId,
            };

            // A Permalink left behind by an earlier deletion, still pointing at a ReleaseVersion that no
            // longer exists.
            var strandedPermalink = new Permalink
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = Guid.NewGuid(),
                SubjectId = orphanedSubjectId,
            };

            // This Permalink's Subject is still attached to a surviving ReleaseVersion, so it must be kept.
            var sharedSubjectPermalink = new Permalink
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = null,
                SubjectId = sharedSubjectId,
            };

            // This Permalink has nothing to do with the ReleaseVersion being deleted.
            var unrelatedPermalink = new Permalink
            {
                Id = Guid.NewGuid(),
                ReleaseVersionId = survivingReleaseVersion.Id,
                SubjectId = Guid.NewGuid(),
            };

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.AddRange(releaseVersion, survivingReleaseVersion);
                context.Permalinks.AddRange(
                    legacyPermalink,
                    strandedPermalink,
                    sharedSubjectPermalink,
                    unrelatedPermalink
                );
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryStatisticsDbContext(contextId))
            {
                context.ReleaseSubject.AddRange(
                    new ReleaseSubject { ReleaseVersionId = releaseVersion.Id, SubjectId = orphanedSubjectId },
                    new ReleaseSubject { ReleaseVersionId = releaseVersion.Id, SubjectId = sharedSubjectId },
                    new ReleaseSubject { ReleaseVersionId = survivingReleaseVersion.Id, SubjectId = sharedSubjectId }
                );
                await context.SaveChangesAsync();
            }

            var releaseDataFilesService = new Mock<IReleaseDataFileService>(Strict);
            var releaseFileService = new Mock<IReleaseFileService>(Strict);
            var dataSetUploadRepository = new Mock<IDataSetUploadRepository>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);
            var releasePublishingStatusRepository = new Mock<IReleasePublishingStatusRepository>(Strict);
            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var publicBlobStorageService = new Mock<IPublicBlobStorageService>(Strict);
            var processorClient = new Mock<IProcessorClient>(Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);

            const bool forceDeleteRelatedData = false;

            releaseDataFilesService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            releaseFileService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            dataSetUploadRepository
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Unit.Instance);

            IReadOnlyDictionary<Guid, IStorageDataSet> dataSets = new Dictionary<Guid, IStorageDataSet>();

            releaseDataSetService.Setup(mock => mock.ResolveAll(releaseVersion.Id)).ReturnsAsync(dataSets);

            releaseDataSetService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData))
                .Callback(() =>
                    releaseDataFilesService.Verify(
                        mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                        Times.Once
                    )
                )
                .Returns(Task.CompletedTask);

            releasePublishingStatusRepository
                .Setup(mock => mock.RemovePublisherReleaseStatuses(new List<Guid> { releaseVersion.Id }))
                .Returns(Task.CompletedTask);

            privateCacheService
                .Setup(mock =>
                    mock.DeleteCacheFolderAsync(
                        ItIs.DeepEqualTo(new PrivateReleaseContentFolderCacheKey(releaseVersion.Id))
                    )
                )
                .Returns(Task.CompletedTask);

            // As this is a Strict mock, deleting the snapshots of any other Permalink would fail the test.
            foreach (var permalinkId in new[] { legacyPermalink.Id, strandedPermalink.Id })
            {
                publicBlobStorageService
                    .Setup(mock => mock.DeleteBlob(BlobContainers.PermalinkSnapshots, $"{permalinkId}.json.zst"))
                    .Returns(Task.CompletedTask);

                publicBlobStorageService
                    .Setup(mock => mock.DeleteBlob(BlobContainers.PermalinkSnapshots, $"{permalinkId}.csv.zst"))
                    .Returns(Task.CompletedTask);
            }

            publicBlobStorageService
                .Setup(mock => mock.DeleteBlobs(BlobContainers.PublicReleaseFiles, $"{releaseVersion.Id}/", null))
                .Returns(Task.CompletedTask);

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeleteRelatedData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(Unit.Instance);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.All, []);
            userPreReleaseRoleRepository
                .Setup(mock => mock.RemoveMany(It.IsAny<List<UserPreReleaseRole>>(), default))
                .Returns(Task.CompletedTask);

            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: statisticsDbContext,
                    releaseDataFileService: releaseDataFilesService.Object,
                    releaseFileService: releaseFileService.Object,
                    dataSetUploadRepository: dataSetUploadRepository.Object,
                    releaseDataSetService: releaseDataSetService.Object,
                    releasePublishingStatusRepository: releasePublishingStatusRepository.Object,
                    privateCacheService: privateCacheService.Object,
                    publicBlobStorageService: publicBlobStorageService.Object,
                    processorClient: processorClient.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id);

                result.AssertRight();

                VerifyAllMocks(publicBlobStorageService);

                // The Permalinks of the orphaned Subject are gone, however they referenced their
                // ReleaseVersion, while those still claimed by a surviving ReleaseVersion are untouched.
                var remainingPermalinkIds = contentDbContext.Permalinks.Select(p => p.Id).ToList();

                Assert.Equal(2, remainingPermalinkIds.Count);
                Assert.Contains(sharedSubjectPermalink.Id, remainingPermalinkIds);
                Assert.Contains(unrelatedPermalink.Id, remainingPermalinkIds);
            }
        }

        [Fact]
        public async Task ProcessorReturns400_Returns400()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(
                    _dataFixture
                        .DefaultRelease()
                        .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()))
                );

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var processorClient = new Mock<IProcessorClient>(Strict);

            var forceDeletePublicApiData = false;

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeletePublicApiData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(
                    new BadRequestObjectResult(
                        new ValidationProblemViewModel { Errors = [new() { Path = "error path", Code = "error code" }] }
                    )
                );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(context, processorClient: processorClient.Object);

                var result = await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id);

                VerifyAllMocks(processorClient);

                var validationProblem = result.AssertBadRequestWithValidationProblem();

                validationProblem.AssertHasError(expectedPath: "error path", expectedCode: "error code");
            }
        }

        [Fact]
        public async Task ProcessorThrows_Throws()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(
                    _dataFixture
                        .DefaultRelease()
                        .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()))
                );

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var processorClient = new Mock<IProcessorClient>(Strict);

            var forceDeletePublicApiData = false;

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeletePublicApiData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ThrowsAsync(new HttpRequestException());

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(context, processorClient: processorClient.Object);

                await Assert.ThrowsAsync<HttpRequestException>(async () =>
                    await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id)
                );

                VerifyAllMocks(processorClient);
            }
        }

        /// <summary>
        /// A Methodology scheduled with the ReleaseVersion being deleted has to be unscheduled before the
        /// ReleaseVersion row is removed, not after. ScheduledWithReleaseVersionId is an optional foreign
        /// key with no cascading action, and the Methodology is not tracked at that point, so the database
        /// rejects the delete while the reference stands.
        /// </summary>
        /// <remarks>
        /// This runs against SQLite with foreign keys enforced. The EF Core in-memory provider enforces
        /// none, so it would report a pass whichever order the two steps run in.
        /// </remarks>
        [Fact]
        public async Task ScheduledMethodologyIsUnscheduledBeforeReleaseVersionIsDeleted()
        {
            Release release = _dataFixture
                .DefaultRelease()
                .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()));

            var role = new IdentityRole
            {
                Id = Guid.NewGuid().ToString(),
                Name = "BAU User",
                NormalizedName = "BAU USER",
            };

            // Users.CreatedById is a required self-referencing foreign key, so the user has to be created
            // by a user that exists - itself, here.
            var createdById = Guid.NewGuid();

            User createdBy = _dataFixture
                .DefaultUser()
                .WithId(createdById)
                .WithCreatedById(createdById)
                .WithRoleId(role.Id);

            // Version 0 is not an Amendment, so this is hard deleted and the DELETE actually reaches the
            // database. An Amendment is only soft deleted, where the ordering does not matter.
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(release)
                .WithVersion(0)
                .WithCreated(createdById: createdBy.Id);

            // A Methodology owned by another Publication, adopted by this one and scheduled to publish
            // with the ReleaseVersion being deleted. It outlives the ReleaseVersion, so nothing removes
            // it on our behalf.
            var methodology = new Methodology
            {
                Id = Guid.NewGuid(),
                OwningPublicationTitle = "Adopted methodology",
                OwningPublicationSlug = "adopted-methodology",
            };

            var scheduledMethodologyVersion = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                PublishingStrategy = MethodologyPublishingStrategy.WithRelease,
                Status = MethodologyApprovalStatus.Approved,
                ScheduledWithReleaseVersionId = releaseVersion.Id,
                Methodology = methodology,
                CreatedById = createdBy.Id,
            };

            using var sqliteFixture = new SqliteContentDbContextFixture(enforceForeignKeys: true);

            await using (var context = sqliteFixture.CreateContext())
            {
                context.Set<IdentityRole>().Add(role);
                context.Users.Add(createdBy);
                context.ReleaseVersions.Add(releaseVersion);
                context.MethodologyVersions.Add(scheduledMethodologyVersion);
                await context.SaveChangesAsync();
            }

            var releaseDataFilesService = new Mock<IReleaseDataFileService>(Strict);
            var releaseFileService = new Mock<IReleaseFileService>(Strict);
            var dataSetUploadRepository = new Mock<IDataSetUploadRepository>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);
            var releasePublishingStatusRepository = new Mock<IReleasePublishingStatusRepository>(Strict);
            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var publicBlobStorageService = new Mock<IPublicBlobStorageService>(Strict);
            var processorClient = new Mock<IProcessorClient>(Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);

            const bool forceDeleteRelatedData = false;

            releaseDataFilesService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            releaseFileService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            dataSetUploadRepository
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Unit.Instance);

            IReadOnlyDictionary<Guid, IStorageDataSet> dataSets = new Dictionary<Guid, IStorageDataSet>();

            releaseDataSetService.Setup(mock => mock.ResolveAll(releaseVersion.Id)).ReturnsAsync(dataSets);

            releaseDataSetService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData))
                .Callback(() =>
                    releaseDataFilesService.Verify(
                        mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                        Times.Once
                    )
                )
                .Returns(Task.CompletedTask);

            releasePublishingStatusRepository
                .Setup(mock => mock.RemovePublisherReleaseStatuses(new List<Guid> { releaseVersion.Id }))
                .Returns(Task.CompletedTask);

            privateCacheService
                .Setup(mock =>
                    mock.DeleteCacheFolderAsync(
                        ItIs.DeepEqualTo(new PrivateReleaseContentFolderCacheKey(releaseVersion.Id))
                    )
                )
                .Returns(Task.CompletedTask);

            publicBlobStorageService
                .Setup(mock => mock.DeleteBlobs(BlobContainers.PublicReleaseFiles, $"{releaseVersion.Id}/", null))
                .Returns(Task.CompletedTask);

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeleteRelatedData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(Unit.Instance);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.All, []);
            userPreReleaseRoleRepository
                .Setup(mock => mock.RemoveMany(It.IsAny<IList<UserPreReleaseRole>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            await using (var context = sqliteFixture.CreateContext())
            {
                var releaseVersionService = BuildService(
                    contentDbContext: context,
                    statisticsDbContext: InMemoryStatisticsDbContext(),
                    releaseDataFileService: releaseDataFilesService.Object,
                    releaseFileService: releaseFileService.Object,
                    dataSetUploadRepository: dataSetUploadRepository.Object,
                    releaseDataSetService: releaseDataSetService.Object,
                    releasePublishingStatusRepository: releasePublishingStatusRepository.Object,
                    privateCacheService: privateCacheService.Object,
                    publicBlobStorageService: publicBlobStorageService.Object,
                    processorClient: processorClient.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
                );

                var result = await releaseVersionService.DeleteReleaseVersion(releaseVersion.Id);

                result.AssertRight();
            }

            await using (var context = sqliteFixture.CreateContext())
            {
                Assert.Null(
                    await context
                        .ReleaseVersions.IgnoreQueryFilters()
                        .SingleOrDefaultAsync(rv => rv.Id == releaseVersion.Id)
                );

                // The Methodology survives the ReleaseVersion it was scheduled with, reverted to a draft
                // that publishes immediately
                var updatedMethodologyVersion = await context.MethodologyVersions.SingleAsync(mv =>
                    mv.Id == scheduledMethodologyVersion.Id
                );

                Assert.Null(updatedMethodologyVersion.ScheduledWithReleaseVersionId);
                Assert.True(updatedMethodologyVersion.ScheduledForPublishingImmediately);
                Assert.Equal(MethodologyApprovalStatus.Draft, updatedMethodologyVersion.Status);
            }
        }
    }

    public class DeleteTestReleaseVersionTests : ReleaseVersionServiceTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task Success(bool softDeleted)
        {
            // Arrange
            Release release = _dataFixture
                .DefaultRelease()
                .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()));

            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(release)
                .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                .WithVersion(1)
                .WithSoftDeleted(softDeleted);
            ReleaseVersion anotherReleaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(_dataFixture.DefaultRelease().WithPublication(release.Publication))
                .WithVersion(0);

            var statisticsReleaseVersion = new StatsReleaseVersion
            {
                Id = releaseVersion.Id,
                PublicationId = releaseVersion.Publication.Id,
            };

            // A DataBlock on the ReleaseVersion being deleted, which is also used as a KeyStatistic. The
            // KeyStatistic has to be removed before the DataBlock.
            var dataBlock = _dataFixture
                .DefaultDataBlock()
                .WithLatestPublishedVersion(
                    _dataFixture.DefaultDataBlockVersion().WithReleaseVersion(releaseVersion).Generate()
                )
                .Generate();

            var keyStatistic = new KeyStatisticDataBlock
            {
                DataBlockVersion = dataBlock.LatestPublishedVersion!,
                ReleaseVersionId = releaseVersion.Id,
            };

            // This Methodology is scheduled to go out with the Release being deleted.
            var methodologyScheduledWithRelease = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                PublishingStrategy = MethodologyPublishingStrategy.WithRelease,
                ScheduledWithReleaseVersionId = releaseVersion.Id,
                Methodology = new Methodology { OwningPublicationTitle = "Methodology scheduled with this Release" },
            };

            // This Methodology has nothing to do with the Release being deleted.
            var methodologyScheduledWithAnotherRelease = new MethodologyVersion
            {
                Id = Guid.NewGuid(),
                PublishingStrategy = MethodologyPublishingStrategy.WithRelease,
                ScheduledWithReleaseVersionId = Guid.NewGuid(),
                Methodology = new Methodology { OwningPublicationTitle = "Methodology scheduled with another Release" },
            };

            var userPreReleaseRoles = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUser())
                .ForIndex(0, s => s.SetReleaseVersion(releaseVersion))
                // This one should not be removed as it is for another ReleaseVersion.
                .ForIndex(1, s => s.SetReleaseVersion(anotherReleaseVersion))
                .GenerateList(2);

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.AddRange(releaseVersion, anotherReleaseVersion);
                context.DataBlocks.Add(dataBlock);
                context.KeyStatisticsDataBlock.Add(keyStatistic);
                context.MethodologyVersions.AddRange(
                    methodologyScheduledWithRelease,
                    methodologyScheduledWithAnotherRelease
                );
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryStatisticsDbContext(contextId))
            {
                context.ReleaseVersion.AddRange(statisticsReleaseVersion);
                await context.SaveChangesAsync();
            }

            var dataSetUploadRepository = new Mock<IDataSetUploadRepository>(Strict);
            var releaseDataFilesService = new Mock<IReleaseDataFileService>(Strict);
            var releaseFileService = new Mock<IReleaseFileService>(Strict);
            var releasePublishingStatusRepository = new Mock<IReleasePublishingStatusRepository>(Strict);
            var releaseDataSetService = new Mock<IReleaseDataSetService>(Strict);
            var footnoteRepository = new Mock<IFootnoteRepository>(Strict);
            var privateCacheService = new Mock<IPrivateBlobCacheService>(Strict);
            var processorClient = new Mock<IProcessorClient>(Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(Strict);
            var publicBlobStorageService = new Mock<IPublicBlobStorageService>(Strict);

            var forceDeleteRelatedData = true;

            dataSetUploadRepository
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Unit.Instance);

            releaseDataFilesService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            releaseFileService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData))
                .ReturnsAsync(Unit.Instance);

            IReadOnlyDictionary<Guid, IStorageDataSet> dataSets = new Dictionary<Guid, IStorageDataSet>();

            releaseDataSetService.Setup(mock => mock.ResolveAll(releaseVersion.Id)).ReturnsAsync(dataSets);

            releaseDataSetService
                .Setup(mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData))
                .Callback(() =>
                    releaseDataFilesService.Verify(
                        mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                        Times.Once
                    )
                )
                .Returns(Task.CompletedTask);

            releasePublishingStatusRepository
                .Setup(mock => mock.RemovePublisherReleaseStatuses(new List<Guid> { releaseVersion.Id }))
                .Returns(Task.CompletedTask);

            privateCacheService
                .Setup(mock =>
                    mock.DeleteCacheFolderAsync(
                        ItIs.DeepEqualTo(new PrivateReleaseContentFolderCacheKey(releaseVersion.Id))
                    )
                )
                .Returns(Task.CompletedTask);

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeleteRelatedData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(Unit.Instance);

            // The files copied into public storage when the ReleaseVersion was published are deleted with it
            publicBlobStorageService
                .Setup(mock => mock.DeleteBlobs(BlobContainers.PublicReleaseFiles, $"{releaseVersion.Id}/", null))
                .Returns(Task.CompletedTask);

            userPreReleaseRoleRepository.SetupQuery(
                ResourceRoleFilter.All,
                [userPreReleaseRoles[0], userPreReleaseRoles[1]]
            );
            userPreReleaseRoleRepository
                .Setup(mock => mock.RemoveMany(ListOf(userPreReleaseRoles[0]), default))
                .Returns(Task.CompletedTask);

            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
            await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
            {
                var releaseVersionService = BuildService(
                    contentDbContext: contentDbContext,
                    statisticsDbContext: statisticsDbContext,
                    dataSetUploadRepository: dataSetUploadRepository.Object,
                    releaseDataFileService: releaseDataFilesService.Object,
                    releaseFileService: releaseFileService.Object,
                    releasePublishingStatusRepository: releasePublishingStatusRepository.Object,
                    releaseDataSetService: releaseDataSetService.Object,
                    footnoteRepository: footnoteRepository.Object,
                    privateCacheService: privateCacheService.Object,
                    processorClient: processorClient.Object,
                    userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object,
                    publicBlobStorageService: publicBlobStorageService.Object
                );

                // Act
                var result = await releaseVersionService.DeleteTestReleaseVersion(releaseVersion.Id);

                // Assert
                releaseDataFilesService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                    Times.Once
                );

                releaseFileService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, forceDeleteRelatedData),
                    Times.Once
                );

                releaseDataSetService.Verify(
                    mock => mock.DeleteAll(releaseVersion.Id, dataSets, !forceDeleteRelatedData),
                    Times.Once
                );

                VerifyAllMocks(
                    privateCacheService,
                    releaseDataFilesService,
                    releaseFileService,
                    footnoteRepository,
                    processorClient,
                    releasePublishingStatusRepository,
                    userPreReleaseRoleRepository,
                    publicBlobStorageService
                );

                result.AssertRight();

                // assert that hard-deleted entities no longer exist
                var hardDeletedRelease = await contentDbContext
                    .ReleaseVersions.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Null(hardDeletedRelease);

                // Assert that Methodologies that were scheduled to go out with this Release are no longer scheduled
                // to do so
                var retrievedMethodologyVersion = await contentDbContext.MethodologyVersions.SingleAsync(m =>
                    m.Id == methodologyScheduledWithRelease.Id
                );
                Assert.True(retrievedMethodologyVersion.ScheduledForPublishingImmediately);
                Assert.Null(retrievedMethodologyVersion.ScheduledWithReleaseVersionId);
                Assert.Equal(MethodologyApprovalStatus.Draft, retrievedMethodologyVersion.Status);
                Assert.InRange(
                    DateTime.UtcNow.Subtract(retrievedMethodologyVersion.Updated!.Value).Milliseconds,
                    0,
                    1500
                );

                // Assert that Methodologies that were scheduled to go out with other Releases remain unaffected
                var unrelatedMethodology = await contentDbContext.MethodologyVersions.SingleAsync(m =>
                    m.Id == methodologyScheduledWithAnotherRelease.Id
                );
                Assert.True(unrelatedMethodology.ScheduledForPublishingWithRelease);
                Assert.Equal(
                    methodologyScheduledWithAnotherRelease.ScheduledWithReleaseVersionId,
                    unrelatedMethodology.ScheduledWithReleaseVersionId
                );

                // Assert that the DataBlock and the KeyStatistic using it have both been deleted.
                // NOTE: this does not guard the order they are deleted in. The KeyStatistic must be deleted
                // before the DataBlock because their foreign key is configured with DeleteBehavior.NoAction,
                // but the in-memory provider does not enforce foreign keys, and cascades the KeyStatistic away
                // with the ReleaseVersion regardless. Only a relational provider with foreign keys enforced
                // would catch a regression in the ordering.
                Assert.Empty(contentDbContext.KeyStatisticsDataBlock);
                Assert.Empty(contentDbContext.KeyStatistics);
                Assert.Empty(contentDbContext.DataBlockVersions);
                Assert.Empty(contentDbContext.DataBlocks);

                // We expect the Statistics ReleaseVersion to be deleted immediately for test ReleaseVersions,
                // as they do not use Subjects large enough to warrant using the stored procedure that cleans up
                // soft-deleted Subjects.
                Assert.Null(
                    await statisticsDbContext.ReleaseVersion.SingleOrDefaultAsync(rv =>
                        rv.Id == statisticsReleaseVersion.Id
                    )
                );
            }
        }

        [Fact]
        public async Task ProcessorReturns400_Returns400()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(
                    _dataFixture
                        .DefaultRelease()
                        .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()))
                );

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var processorClient = new Mock<IProcessorClient>(Strict);

            var forceDeletePublicApiData = true;

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeletePublicApiData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(
                    new BadRequestObjectResult(
                        new ValidationProblemViewModel { Errors = [new() { Path = "error path", Code = "error code" }] }
                    )
                );

            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                processorClient: processorClient.Object
            );

            var result = await releaseVersionService.DeleteTestReleaseVersion(releaseVersion.Id);

            VerifyAllMocks(processorClient);

            var validationProblem = result.AssertBadRequestWithValidationProblem();

            validationProblem.AssertHasError(expectedPath: "error path", expectedCode: "error code");
        }

        [Fact]
        public async Task ProcessorThrows_Throws()
        {
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithRelease(
                    _dataFixture
                        .DefaultRelease()
                        .WithPublication(_dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme()))
                );

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.ReleaseVersions.Add(releaseVersion);
                await context.SaveChangesAsync();
            }

            var processorClient = new Mock<IProcessorClient>(Strict);

            var forceDeletePublicApiData = true;

            processorClient
                .Setup(mock =>
                    mock.BulkDeleteDataSetVersions(
                        releaseVersion.Id,
                        forceDeletePublicApiData,
                        It.IsAny<CancellationToken>()
                    )
                )
                .ThrowsAsync(new HttpRequestException());

            await using var statisticsDbContext = InMemoryStatisticsDbContext(contextId);
            await using var contentDbContext = InMemoryApplicationDbContext(contextId);

            var releaseVersionService = BuildService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                processorClient: processorClient.Object
            );

            await Assert.ThrowsAsync<HttpRequestException>(async () =>
                await releaseVersionService.DeleteTestReleaseVersion(releaseVersion.Id)
            );

            VerifyAllMocks(processorClient);
        }
    }

    public class UpdatePreReleaseAccessListTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task WhenReleaseVersionHasNoPreReleaseAccessList_UpdatesPreReleaseAccessList()
        {
            // Arrange
            ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithPreReleaseAccessList(null);

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease().WithVersions(_ => [releaseVersion])]);

            var request = new ReleaseVersionPreReleaseAccessListUpdateRequest
            {
                PreReleaseAccessList = "Updated access list",
            };

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(contentDbContext: context);

                // Act
                var result = await sut.UpdatePreReleaseAccessList(releaseVersion.Id, request);

                // Assert - View model
                result.AssertRight();
            }

            // Assert - Database
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context.ReleaseVersions.SingleAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Equal(request.PreReleaseAccessList, actualReleaseVersion.PreReleaseAccessList);
            }
        }

        [Fact]
        public async Task WhenReleaseVersionHasPreReleaseAccessList_UpdatesPreReleaseAccessList()
        {
            // Arrange
            ReleaseVersion releaseVersion = _dataFixture
                .DefaultReleaseVersion()
                .WithPreReleaseAccessList("Original access list");

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease().WithVersions(_ => [releaseVersion])]);

            var request = new ReleaseVersionPreReleaseAccessListUpdateRequest
            {
                PreReleaseAccessList = "Updated access list",
            };

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(contentDbContext: context);

                // Act
                var result = await sut.UpdatePreReleaseAccessList(releaseVersion.Id, request);

                // Assert - View model
                result.AssertRight();
            }

            // Assert - Database
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context.ReleaseVersions.SingleAsync(rv => rv.Id == releaseVersion.Id);

                Assert.Equal(request.PreReleaseAccessList, actualReleaseVersion.PreReleaseAccessList);
            }
        }

        [Fact]
        public async Task WhenReleaseVersionDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            var releaseVersionId = Guid.NewGuid();

            var request = new ReleaseVersionPreReleaseAccessListUpdateRequest
            {
                PreReleaseAccessList = "Updated access list",
            };

            await using var context = InMemoryApplicationDbContext();
            var sut = BuildService(context);

            // Act
            var outcome = await sut.UpdatePreReleaseAccessList(releaseVersionId, request);

            // Assert
            outcome.AssertNotFound();
        }
    }

    public class UpdatePublishedDisplayDateTests : ReleaseVersionServiceTests
    {
        [Fact]
        public async Task WhenReleaseVersionIsPublished_UpdatesPublishedDisplayDate()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture.DefaultRelease(publishedVersions: 1, year: 2024),
                        _dataFixture.DefaultRelease(publishedVersions: 2, year: 2025),
                    ]
                );

            var release2024 = publication.Releases.Single(r => r.Year == 2024);
            var release2025 = publication.Releases.Single(r => r.Year == 2025);

            // Capture the original published display dates for the versions that should NOT be altered
            var release2024Version0OriginalDisplayDate = release2024.Versions[0].PublishedDisplayDate;
            var release2025Version0OriginalDisplayDate = release2025.Versions[0].PublishedDisplayDate;

            var request = new ReleaseVersionPublishedDisplayDateUpdateRequest
            {
                PublishedDisplayDate = DateTimeOffset.Parse("2022-01-01T09:30:00.0000000+00:00"),
            };

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var service = BuildService(contentDbContext: context);

                var result = await service.UpdatePublishedDisplayDate(release2025.Versions[1].Id, request);

                result.AssertRight();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                // Verify the targeted release version (release 2025, version 1) had its published display date updated
                var updatedReleaseVersion = await context.ReleaseVersions.SingleAsync(rv =>
                    rv.Id == release2025.Versions[1].Id
                );
                Assert.Equal(request.PublishedDisplayDate, updatedReleaseVersion.PublishedDisplayDate);

                // Verify the release 2024 (version 0) was NOT altered
                var release2024Version0 = await context.ReleaseVersions.SingleAsync(rv =>
                    rv.Id == release2024.Versions[0].Id
                );
                Assert.Equal(release2024Version0OriginalDisplayDate, release2024Version0.PublishedDisplayDate);

                // Verify release 2025 version 0 was NOT altered
                var release2025Version0 = await context.ReleaseVersions.SingleAsync(rv =>
                    rv.Id == release2025.Versions[0].Id
                );
                Assert.Equal(release2025Version0OriginalDisplayDate, release2025Version0.PublishedDisplayDate);
            }
        }

        [Fact]
        public async Task WhenReleaseVersionIsNotPublished_ReturnsBadRequest()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            var request = new ReleaseVersionPublishedDisplayDateUpdateRequest
            {
                PublishedDisplayDate = DateTimeOffset.Parse("2022-01-01T09:30:00.0000000+00:00"),
            };

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var service = BuildService(context);

                var result = await service.UpdatePublishedDisplayDate(publication.Releases[0].Versions[0].Id, request);

                result.AssertBadRequest(ValidationErrorMessages.ReleaseVersionNotPublished);
            }
        }

        [Fact]
        public async Task WhenPublishedDisplayDateHasLocalOffset_ConvertsPublishedDisplayDateToUtc()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var request = new ReleaseVersionPublishedDisplayDateUpdateRequest
            {
                PublishedDisplayDate = DateTimeOffset.Parse("2022-08-08T09:30:00.0000000+01:00"),
            };

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var service = BuildService(contentDbContext: context);

                var result = await service.UpdatePublishedDisplayDate(publication.Releases[0].Versions[0].Id, request);

                result.AssertRight();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var saved = await context.ReleaseVersions.SingleAsync(rv =>
                    rv.Id == publication.Releases[0].Versions[0].Id
                );

                // Make sure the request date was converted to UTC before it was updated on the release version
                Assert.Equal(TimeSpan.Zero, saved.PublishedDisplayDate?.Offset);
                Assert.Equal(request.PublishedDisplayDate, saved.PublishedDisplayDate);
            }
        }
    }

    public class ListUsersReleasesForApprovalTests : ReleaseVersionServiceTests
    {
        private readonly DataFixture _fixture = new();

        [Fact]
        public async Task OnlyReturnsTenantReleases()
        {
            var contextId = Guid.NewGuid().ToString();

            var (eesPublication, egsPublication) = _fixture
                .DefaultPublication()
                .ForIndex(0, s => s.SetTheme(_fixture.DefaultTheme().WithTenant("ees")))
                .ForIndex(1, s => s.SetTheme(_fixture.DefaultTheme().WithTenant("egs")))
                .WithReleases(_ =>
                    ListOf<Release>(
                        _fixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                _fixture
                                    .DefaultReleaseVersion()
                                    .WithApprovalStatus(ReleaseApprovalStatus.HigherLevelReview)
                                    .Generate(1)
                            )
                    )
                )
                .GenerateTuple2();

            var approverPublicationRolesForUser = _fixture
                .DefaultUserPublicationRole()
                .WithUser(User)
                .WithRole(PublicationRole.Approver)
                .WithPublications([eesPublication, egsPublication])
                .GenerateList();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.AddRange(eesPublication, egsPublication);
                await context.SaveChangesAsync();
            }

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(Strict);
            userPublicationRoleRepository.SetupQuery(
                ResourceRoleFilter.ActiveOnly,
                [.. approverPublicationRolesForUser]
            );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var service = BuildService(
                    context,
                    userPublicationRoleRepository: userPublicationRoleRepository.Object,
                    tenantKey: "egs"
                );

                var result = await service.ListUsersReleasesForApproval();

                var viewModel = Assert.Single(result.AssertRight());
                Assert.Equal(egsPublication.Releases[0].Versions[0].Id, viewModel.Id);
            }
        }

        [Fact]
        public async Task UserHasApproverRoleOnPublications()
        {
            var contextId = Guid.NewGuid().ToString();

            User otherUser = _fixture.DefaultUser();

            var publications = _fixture
                .DefaultPublication()
                .WithTheme(_fixture.DefaultTheme())
                .WithReleases(_ =>
                    ListOf<Release>(
                        _fixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                _fixture
                                    .DefaultReleaseVersion()
                                    .WithApprovalStatus(ReleaseApprovalStatus.Draft)
                                    .Generate(1)
                            ),
                        _fixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                _fixture
                                    .DefaultReleaseVersion()
                                    .WithApprovalStatus(ReleaseApprovalStatus.HigherLevelReview)
                                    .Generate(1)
                            ),
                        _fixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                _fixture
                                    .DefaultReleaseVersion()
                                    .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                                    .Generate(1)
                            ),
                        _fixture
                            .DefaultRelease()
                            .WithVersions(_ =>
                                _fixture
                                    .DefaultReleaseVersion()
                                    .WithApprovalStatus(ReleaseApprovalStatus.HigherLevelReview)
                                    .Generate(1)
                            )
                    )
                )
                .GenerateList(3);

            var drafterPublicationRoleForUser = _fixture
                .DefaultUserPublicationRole()
                .WithUser(User)
                .WithRole(PublicationRole.Drafter)
                .WithPublication(publications[0])
                .Generate();

            var approverPublicationRoleForUser = _fixture
                .DefaultUserPublicationRole()
                .WithUser(User)
                .WithRole(PublicationRole.Approver)
                .WithPublication(publications[1])
                .Generate();

            var drafterPublicationRolesForOtherUser = _fixture
                .DefaultUserPublicationRole()
                .WithUser(otherUser)
                .WithRole(PublicationRole.Drafter)
                .WithPublications(publications)
                .GenerateList();

            var approverPublicationRolesForOtherUser = _fixture
                .DefaultUserPublicationRole()
                .WithUser(otherUser)
                .WithRole(PublicationRole.Approver)
                .WithPublications(publications)
                .GenerateList();

            var releaseVersion1WithApproverRoleForUser = publications[1].Releases[1].Versions.Single();
            var releaseVersion2WithApproverRoleForUser = publications[1].Releases[3].Versions.Single();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.AddRange(publications);
                await context.SaveChangesAsync();
            }

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(Strict);
            userPublicationRoleRepository.SetupQuery(
                ResourceRoleFilter.ActiveOnly,
                [
                    drafterPublicationRoleForUser,
                    approverPublicationRoleForUser,
                    .. drafterPublicationRolesForOtherUser,
                    .. approverPublicationRolesForOtherUser,
                ]
            );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var service = BuildService(
                    context,
                    userPublicationRoleRepository: userPublicationRoleRepository.Object
                );

                var result = await service.ListUsersReleasesForApproval();

                var viewModels = result.AssertRight();

                // Assert that the only Releases returned for this user are the Releases where they have Approver
                // role on the overarching Publication and the Releases are in Higher Review.
                Assert.Equal(2, viewModels.Count);
                Assert.Equal(releaseVersion1WithApproverRoleForUser.Id, viewModels[0].Id);
                Assert.Equal(releaseVersion2WithApproverRoleForUser.Id, viewModels[1].Id);
            }

            VerifyAllMocks(userPublicationRoleRepository);
        }
    }

    private ReleaseVersionService BuildService(
        ContentDbContext? contentDbContext = null,
        StatisticsDbContext? statisticsDbContext = null,
        IReleaseVersionRepository? releaseVersionRepository = null,
        IReleaseFileRepository? releaseFileRepository = null,
        IReleaseFileService? releaseFileService = null,
        IReleaseDataFileService? releaseDataFileService = null,
        IDataSetUploadRepository? dataSetUploadRepository = null,
        IDataImportService? dataImportService = null,
        IFootnoteRepository? footnoteRepository = null,
        IDataBlockService? dataBlockService = null,
        IReleasePublishingStatusRepository? releasePublishingStatusRepository = null,
        IReleaseDataSetService? releaseDataSetService = null,
        IDataSetVersionService? dataSetVersionService = null,
        IProcessorClient? processorClient = null,
        IPrivateBlobCacheService? privateCacheService = null,
        IPublicBlobStorageService? publicBlobStorageService = null,
        IUserPreReleaseRoleRepository? userPreReleaseRoleRepository = null,
        IUserPublicationRoleRepository? userPublicationRoleRepository = null,
        IReleaseSlugValidator? releaseSlugValidator = null,
        IRolloverReviewService? rolloverReviewService = null,
        ILogger<ReleaseVersionService>? logger = null,
        string tenantKey = TenantOptions.DefaultKey
    )
    {
        var userService = AlwaysTrueUserService();

        userService.Setup(s => s.GetUserId()).Returns(User.Id);

        contentDbContext ??= InMemoryApplicationDbContext();

        return new ReleaseVersionService(
            contentDbContext,
            statisticsDbContext ?? Mock.Of<StatisticsDbContext>(Strict),
            AdminMapper(),
            new PersistenceHelper<ContentDbContext>(contentDbContext),
            userService.Object,
            releaseVersionRepository ?? Mock.Of<IReleaseVersionRepository>(Strict),
            releaseFileRepository ?? new ReleaseFileRepository(contentDbContext),
            releaseDataFileService ?? Mock.Of<IReleaseDataFileService>(Strict),
            releaseFileService ?? Mock.Of<IReleaseFileService>(Strict),
            dataSetUploadRepository ?? Mock.Of<IDataSetUploadRepository>(Strict),
            dataImportService ?? Mock.Of<IDataImportService>(Strict),
            footnoteRepository ?? Mock.Of<IFootnoteRepository>(Strict),
            dataBlockService ?? Mock.Of<IDataBlockService>(Strict),
            releasePublishingStatusRepository ?? Mock.Of<IReleasePublishingStatusRepository>(Strict),
            releaseDataSetService ?? Mock.Of<IReleaseDataSetService>(Strict),
            dataSetVersionService ?? Mock.Of<IDataSetVersionService>(Strict),
            processorClient ?? Mock.Of<IProcessorClient>(Strict),
            privateCacheService ?? Mock.Of<IPrivateBlobCacheService>(Strict),
            publicBlobStorageService ?? Mock.Of<IPublicBlobStorageService>(Strict),
            _organisationsValidator.Build(),
            userPreReleaseRoleRepository ?? Mock.Of<IUserPreReleaseRoleRepository>(Strict),
            userPublicationRoleRepository ?? Mock.Of<IUserPublicationRoleRepository>(Strict),
            releaseSlugValidator ?? new ReleaseSlugValidatorMockBuilder().Build(),
            rolloverReviewService ?? new RolloverReviewService(contentDbContext),
            logger ?? Mock.Of<ILogger<ReleaseVersionService>>(Strict),
            new TenantOptions { Key = tenantKey }.ToOptionsWrapper()
        );
    }
}
