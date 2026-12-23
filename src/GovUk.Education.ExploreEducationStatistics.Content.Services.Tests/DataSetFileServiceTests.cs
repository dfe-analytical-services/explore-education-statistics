using GovUk.Education.ExploreEducationStatistics.Analytics.Common.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Requests;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Requests;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using Footnote = GovUk.Education.ExploreEducationStatistics.Data.Model.Footnote;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Tests;

public class DataSetFileServiceTests
{
    private readonly DataFixture _dataFixture = new();

    public class GetDataSetFileTests : DataSetFileServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            // Added in non-alphabetical order to check that DfE is ordered first
            Organisation skillsEngland = _dataFixture.DefaultOrganisation().WithTitle("Skills England");
            Organisation departmentForEducation = _dataFixture
                .DefaultOrganisation()
                .WithTitle(Organisation.DepartmentForEducationTitle);
            releaseVersion.PublishingOrganisations = [skillsEngland, departmentForEducation];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithPublicApiDataSetId(Guid.NewGuid())
                .WithPublicApiDataSetVersion(major: 2, minor: 1)
                .WithFile(
                    _dataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileVersionGeographicLevels([GeographicLevel.Country])
                        .WithCsvOnlyGeographicLevels([GeographicLevel.Institution])
                );

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync(
                    """
                    col_1,col_2
                    1,2
                    3,4
                    """.ToStream()
                );

            var footnotes = new List<Footnote>
            {
                new() { Id = Guid.NewGuid(), Content = "Footnote 1" },
                new() { Id = Guid.NewGuid(), Content = "Footnote 2" },
            };

            var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);
            footnoteRepository
                .Setup(s => s.GetFootnotes(releaseVersion.Id, releaseFile.File.SubjectId))
                .ReturnsAsync(footnotes);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    footnoteRepository: footnoteRepository.Object
                );

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                var viewModel = result.AssertRight();

                Assert.Equal(releaseFile.File.DataSetFileId, viewModel.Id);
                Assert.Equal(releaseFile.Name, viewModel.Title);
                Assert.Equal(releaseFile.Summary, viewModel.Summary);

                Assert.Equal(releaseVersion.Id, viewModel.Release.Id);
                Assert.Equal(releaseVersion.Release.Title, viewModel.Release.Title);
                Assert.Equal(releaseVersion.Release.Slug, viewModel.Release.Slug);
                Assert.Equal(releaseVersion.Type, viewModel.Release.Type);
                Assert.True(viewModel.Release.IsLatestPublishedRelease);
                Assert.False(viewModel.Release.IsSuperseded);
                Assert.Equal(releaseVersion.PublishedDisplayDate, viewModel.Release.Published);
                Assert.Equal(releaseFile.Published, viewModel.Release.LastUpdated);

                Assert.Equal(publication.Id, viewModel.Release.Publication.Id);
                Assert.Equal(publication.Title, viewModel.Release.Publication.Title);
                Assert.Equal(publication.Slug, viewModel.Release.Publication.Slug);
                Assert.Equal(publication.Theme.Title, viewModel.Release.Publication.ThemeTitle);

                Assert.Equal(2, viewModel.Release.PublishingOrganisations.Count);
                AssertOrganisation(departmentForEducation, viewModel.Release.PublishingOrganisations[0]);
                AssertOrganisation(skillsEngland, viewModel.Release.PublishingOrganisations[1]);

                Assert.Equal(releaseFile.FileId, viewModel.File.Id);
                Assert.Equal(releaseFile.File.Filename, viewModel.File.Name);
                Assert.Equal(releaseFile.File.DisplaySize(), viewModel.File.Size);
                Assert.Equal(releaseFile.File.SubjectId, viewModel.File.SubjectId);

                var meta = releaseFile.File.DataSetFileMeta!;

                Assert.Equal(meta.NumDataFileRows, viewModel.File.Meta.NumDataFileRows);
                Assert.Equal([GeographicLevel.Country.GetEnumLabel()], viewModel.File.Meta.GeographicLevels);
                Assert.Equal([GeographicLevel.Institution.GetEnumLabel()], viewModel.File.Meta.GeographicLevelsCsvOnly);
                Assert.Equal(
                    TimePeriodLabelFormatter.Format(
                        meta.TimePeriodRange.Start.Period,
                        meta.TimePeriodRange.Start.TimeIdentifier
                    ),
                    viewModel.File.Meta.TimePeriodRange.From
                );
                Assert.Equal(
                    TimePeriodLabelFormatter.Format(
                        meta.TimePeriodRange.End.Period,
                        meta.TimePeriodRange.End.TimeIdentifier
                    ),
                    viewModel.File.Meta.TimePeriodRange.To
                );
                Assert.Equal(meta.Filters.Select(f => f.Label).ToList(), viewModel.File.Meta.Filters);
                Assert.Equal(meta.Indicators.Select(i => i.Label).ToList(), viewModel.File.Meta.Indicators);

                Assert.Equal(
                    meta.Filters.Select(f => new LabelValue(f.Label, f.ColumnName))
                        .Concat(meta.Indicators.Select(i => new LabelValue(i.Label, i.ColumnName)))
                        .OrderBy(variable => variable.Value)
                        .ToList(),
                    viewModel.File.Variables
                );

                Assert.Equal(["col_1", "col_2"], viewModel.File.DataCsvPreview.Headers);
                Assert.Equal(2, viewModel.File.DataCsvPreview.Rows.Count);
                Assert.Equal(["1", "2"], viewModel.File.DataCsvPreview.Rows[0]);
                Assert.Equal(["3", "4"], viewModel.File.DataCsvPreview.Rows[1]);

                Assert.Equal(2, viewModel.Footnotes.Count);
                Assert.Equal(footnotes[0].Id, viewModel.Footnotes[0].Id);
                Assert.Equal(footnotes[0].Content, viewModel.Footnotes[0].Label);
                Assert.Equal(footnotes[1].Id, viewModel.Footnotes[1].Id);
                Assert.Equal(footnotes[1].Content, viewModel.Footnotes[1].Label);

                Assert.NotNull(viewModel.Api);
                Assert.Equal(releaseFile.PublicApiDataSetId, viewModel.Api.Id);
                Assert.Equal("2.1", viewModel.Api.Version);
            }
        }

        [Fact]
        public async Task NoPublishingOrganisations_ReturnsEmptyList()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync("col_1\n1".ToStream());

            var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);
            footnoteRepository
                .Setup(s => s.GetFootnotes(releaseVersion.Id, releaseFile.File.SubjectId))
                .ReturnsAsync([]);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    footnoteRepository: footnoteRepository.Object
                );

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                var viewModel = result.AssertRight();

                Assert.Empty(viewModel.Release.PublishingOrganisations);
            }
        }

        private static void AssertOrganisation(Organisation expected, DataSetFileOrganisationViewModel actual)
        {
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Title, actual.Title);
        }

        [Fact]
        public async Task AmendedRelease_ReturnsFileOfLatestVersion()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 2)])
                .WithTheme(_dataFixture.DefaultTheme());

            var previousVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 0);
            var latestVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 1);

            var dataSetFileId = Guid.NewGuid();

            var releaseFiles = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersions([previousVersion, latestVersion])
                .WithFiles(_dataFixture.DefaultFile(FileType.Data).WithDataSetFileId(dataSetFileId).GenerateList(2))
                .GenerateList();

            var latestReleaseFile = releaseFiles.Single(rf => rf.ReleaseVersionId == latestVersion.Id);

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.AddRange(releaseFiles);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(latestVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == latestReleaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync("col_1\n1".ToStream());

            var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);
            footnoteRepository
                .Setup(s => s.GetFootnotes(latestVersion.Id, latestReleaseFile.File.SubjectId))
                .ReturnsAsync([]);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    footnoteRepository: footnoteRepository.Object
                );

                var result = await service.GetDataSetFile(dataSetFileId, CancellationToken.None);

                var viewModel = result.AssertRight();

                Assert.Equal(latestVersion.Id, viewModel.Release.Id);
                Assert.Equal(latestReleaseFile.FileId, viewModel.File.Id);
            }
        }

        [Fact]
        public async Task NoReleaseFile_ReturnsNotFound()
        {
            await using var contentDbContext = InMemoryContentDbContext();

            var service = SetupService(contentDbContext);

            var result = await service.GetDataSetFile(Guid.NewGuid(), CancellationToken.None);

            result.AssertNotFound();
        }

        [Fact]
        public async Task ReleaseVersionNotPublished_ReturnsNotFound()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)])
                .WithTheme(_dataFixture.DefaultTheme());

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext);

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                result.AssertNotFound();
            }
        }

        [Fact]
        public async Task ReleaseVersionPublishedInFuture_ReturnsNotFound()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease()
                            .WithVersions([
                                _dataFixture.DefaultReleaseVersion().WithPublished(DateTimeOffset.UtcNow.AddDays(1)),
                            ]),
                    ]
                )
                .WithTheme(_dataFixture.DefaultTheme());

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext);

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                result.AssertNotFound();
            }
        }

        [Fact]
        public async Task ReleaseVersionNotLatestPublished_ReturnsNotFound()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 2)])
                .WithTheme(_dataFixture.DefaultTheme());

            var previousVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 0);

            // The data set file only exists on the previous version, i.e. it was removed on amendment
            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(previousVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(previousVersion.Id, CancellationToken.None))
                .ReturnsAsync(false);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext, releaseVersionRepository: releaseVersionRepository.Object);

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                result.AssertNotFound();
            }
        }

        [Fact]
        public async Task BlobStreamUnavailable_ReturnsError()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync(new NotFoundResult());

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object
                );

                var result = await service.GetDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                result.AssertNotFound();
            }
        }
    }

    public class DownloadDataSetFileTests : DataSetFileServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync("Test csv".ToStream());

            IAnalyticsCaptureRequest? capturedRequest = null;
            var analyticsManager = new Mock<IAnalyticsManager>(MockBehavior.Strict);
            analyticsManager
                .Setup(s => s.Add(It.IsAny<IAnalyticsCaptureRequest>(), CancellationToken.None))
                .Callback((IAnalyticsCaptureRequest request, CancellationToken _) => capturedRequest = request)
                .Returns(Task.CompletedTask);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    analyticsManager: analyticsManager.Object
                );

                var result = await service.DownloadDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                var fileStreamResult = Assert.IsType<FileStreamResult>(result);
                Assert.Equal("text/csv", fileStreamResult.ContentType);
                Assert.Equal(releaseFile.File.Filename, fileStreamResult.FileDownloadName);
                Assert.Equal("Test csv", fileStreamResult.FileStream.ReadToEnd());

                var captureRequest = Assert.IsType<CaptureCsvDownloadRequest>(capturedRequest);
                Assert.Equal(publication.Title, captureRequest.PublicationName);
                Assert.Equal(releaseVersion.Id, captureRequest.ReleaseVersionId);
                Assert.Equal(releaseVersion.Release.Title, captureRequest.ReleaseName);
                Assert.Equal(releaseVersion.Release.Label, captureRequest.ReleaseLabel);
                Assert.Equal(releaseFile.File.SubjectId, captureRequest.SubjectId);
                Assert.Equal(releaseFile.Name, captureRequest.DataSetTitle);
            }
        }

        [Fact]
        public async Task NoReleaseFile_ReturnsNotFound()
        {
            await using var contentDbContext = InMemoryContentDbContext();

            var service = SetupService(contentDbContext);

            var result = await service.DownloadDataSetFile(Guid.NewGuid(), CancellationToken.None);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task ReleaseVersionNotLatestPublished_ReturnsNotFound()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 2)])
                .WithTheme(_dataFixture.DefaultTheme());

            var previousVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 0);

            // The data set file only exists on the previous version, i.e. it was removed on amendment
            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(previousVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(previousVersion.Id, CancellationToken.None))
                .ReturnsAsync(false);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext, releaseVersionRepository: releaseVersionRepository.Object);

                var result = await service.DownloadDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                Assert.IsType<NotFoundResult>(result);
            }
        }

        [Fact]
        public async Task AnalyticsErrors_StillReturnsFile()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync("Test csv".ToStream());

            var analyticsManager = new Mock<IAnalyticsManager>(MockBehavior.Strict);
            analyticsManager
                .Setup(s => s.Add(It.IsAny<IAnalyticsCaptureRequest>(), CancellationToken.None))
                .ThrowsAsync(new Exception("Analytics error"));

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    analyticsManager: analyticsManager.Object
                );

                var result = await service.DownloadDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                var fileStreamResult = Assert.IsType<FileStreamResult>(result);
                Assert.Equal("Test csv", fileStreamResult.FileStream.ReadToEnd());
            }
        }

        [Fact]
        public async Task FileHasNoSubjectId_SkipsAnalytics()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            File file = _dataFixture.DefaultFile(FileType.Data);
            file.SubjectId = null;

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(file);

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync("Test csv".ToStream());

            var analyticsManager = new Mock<IAnalyticsManager>(MockBehavior.Strict);

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    analyticsManager: analyticsManager.Object
                );

                var result = await service.DownloadDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                Assert.IsType<FileStreamResult>(result);
                analyticsManager.VerifyNoOtherCalls();
            }
        }

        [Fact]
        public async Task BlobStreamUnavailable_ReturnsError()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(_dataFixture.DefaultTheme());

            var releaseVersion = publication.Releases[0].Versions[0];

            ReleaseFile releaseFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(releaseVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.Add(releaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            var releaseVersionRepository = new Mock<IReleaseVersionRepository>(MockBehavior.Strict);
            releaseVersionRepository
                .Setup(s => s.IsLatestPublishedReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(true);

            var releaseFileBlobService = new Mock<IReleaseFileBlobService>(MockBehavior.Strict);
            releaseFileBlobService
                .Setup(s =>
                    s.GetDownloadStream(It.Is<ReleaseFile>(rf => rf.Id == releaseFile.Id), CancellationToken.None)
                )
                .ReturnsAsync(new NotFoundResult());

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(
                    contentDbContext,
                    releaseVersionRepository: releaseVersionRepository.Object,
                    releaseFileBlobService: releaseFileBlobService.Object,
                    analyticsManager: new Mock<IAnalyticsManager>().Object
                );

                var result = await service.DownloadDataSetFile(
                    releaseFile.File.DataSetFileId!.Value,
                    CancellationToken.None
                );

                Assert.IsType<NotFoundResult>(result);
            }
        }
    }

    public class ListSitemapItemsTests : DataSetFileServiceTests
    {
        [Fact]
        public async Task Success()
        {
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 2)])
                .WithTheme(_dataFixture.DefaultTheme());

            var previousVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 0);
            var latestVersion = publication.Releases[0].Versions.Single(rv => rv.Version == 1);

            ReleaseFile previousVersionFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(previousVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            ReleaseFile latestVersionFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(latestVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data));

            ReleaseFile ancillaryFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(latestVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Ancillary));

            ReleaseFile replacementInProgressFile = _dataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(latestVersion)
                .WithFile(_dataFixture.DefaultFile(FileType.Data).WithReplacingId(Guid.NewGuid()));

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.AddRange(
                    previousVersionFile,
                    latestVersionFile,
                    ancillaryFile,
                    replacementInProgressFile
                );
                await contentDbContext.SaveChangesAsync();
            }

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext);

                var result = await service.ListSitemapItems();

                var sitemapItems = result.AssertRight();

                var sitemapItem = Assert.Single(sitemapItems); // only on latest version with FileType.Data
                Assert.Equal(latestVersionFile.File.DataSetFileId!.Value.ToString(), sitemapItem.Id);
                Assert.Equal(latestVersionFile.Published, sitemapItem.LastModified);
            }
        }

        [Theory]
        [InlineData("ees")]
        [InlineData("egs")]
        public async Task OnlyReturnsFilesOfConfiguredTenant(string tenant)
        {
            var eesReleaseFile = CreateReleaseFileForTenant("ees");
            var egsReleaseFile = CreateReleaseFileForTenant("egs");

            var contentDbContextId = Guid.NewGuid().ToString();

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                contentDbContext.ReleaseFiles.AddRange(eesReleaseFile, egsReleaseFile);
                await contentDbContext.SaveChangesAsync();
            }

            await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
            {
                var service = SetupService(contentDbContext, tenant: tenant);

                var result = await service.ListSitemapItems();

                var sitemapItem = Assert.Single(result.AssertRight());
                var expectedReleaseFile = tenant == "ees" ? eesReleaseFile : egsReleaseFile;
                Assert.Equal(expectedReleaseFile.File.DataSetFileId!.Value.ToString(), sitemapItem.Id);
            }
        }
    }

    private ReleaseFile CreateReleaseFileForTenant(string tenant)
    {
        Publication publication = _dataFixture
            .DefaultPublication()
            .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)])
            .WithTheme(_dataFixture.DefaultTheme().WithTenant(tenant));

        return _dataFixture
            .DefaultReleaseFile()
            .WithReleaseVersion(publication.Releases[0].Versions[0])
            .WithFile(_dataFixture.DefaultFile(FileType.Data));
    }

    private static DataSetFileService SetupService(
        ContentDbContext contentDbContext,
        IReleaseVersionRepository? releaseVersionRepository = null,
        IReleaseFileBlobService? releaseFileBlobService = null,
        IFootnoteRepository? footnoteRepository = null,
        IAnalyticsManager? analyticsManager = null,
        ILogger<DataSetFileService>? logger = null,
        string tenant = TenantOptions.DefaultKey
    )
    {
        return new DataSetFileService(
            contentDbContext,
            releaseVersionRepository ?? Mock.Of<IReleaseVersionRepository>(MockBehavior.Strict),
            releaseFileBlobService ?? Mock.Of<IReleaseFileBlobService>(MockBehavior.Strict),
            footnoteRepository ?? Mock.Of<IFootnoteRepository>(MockBehavior.Strict),
            analyticsManager ?? Mock.Of<IAnalyticsManager>(),
            new TenantOptions { Key = tenant }.ToOptionsWrapper(),
            logger ?? Mock.Of<ILogger<DataSetFileService>>()
        );
    }
}
