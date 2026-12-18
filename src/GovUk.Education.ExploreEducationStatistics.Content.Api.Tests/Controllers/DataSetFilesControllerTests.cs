using System.Net;
using GovUk.Education.ExploreEducationStatistics.Common;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.IntegrationTests;
using GovUk.Education.ExploreEducationStatistics.Common.IntegrationTests.WebApp;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.Fixtures.Optimised;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Requests;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json.Linq;
using Xunit;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

#pragma warning disable CS9107 // Parameter is captured into the state of the enclosing type and its value is also passed to the base constructor. The value might be captured by the base class as well.

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.Controllers;

// ReSharper disable once ClassNeverInstantiated.Global
public class DataSetFilesControllerTestsFixture()
    : OptimisedContentApiCollectionFixture(capabilities: [ContentApiIntegrationTestCapability.Azurite])
{
    public IPublicBlobStorageService PublicBlobStorageService = null!;

    protected override async Task AfterFactoryConstructed(OptimisedServiceCollectionLookups lookups)
    {
        await base.AfterFactoryConstructed(lookups);

        PublicBlobStorageService = lookups.GetService<IPublicBlobStorageService>();
    }

    public override async Task BeforeEachTest()
    {
        await base.BeforeEachTest();

        await GetContentDbContext().ClearTestData();
    }
}

[CollectionDefinition(nameof(DataSetFilesControllerTestsFixture))]
public class DataSetFilesControllerTestsCollection : ICollectionFixture<DataSetFilesControllerTestsFixture>;

[Collection(nameof(DataSetFilesControllerTestsFixture))]
public abstract class DataSetFilesControllerTests(DataSetFilesControllerTestsFixture fixture)
    : OptimisedIntegrationTestBase<Startup>(fixture)
{
    private static readonly DataFixture DataFixture = new();

    public class DownloadDataSetFileTests(DataSetFilesControllerTestsFixture fixture)
        : DataSetFilesControllerTests(fixture)
    {
        [Fact]
        public async Task DownloadDataSetFile()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(DataFixture.DefaultFile(FileType.Data));

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile("test file contents");

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var response = await fixture
                .CreateClient()
                .GetAsync($"/api/data-set-files/{releaseFile.File.DataSetFileId}/download");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var contentType = response.Content.Headers.GetValues("Content-Type").First();
            Assert.Equal("text/csv", contentType);

            var contentDisposition = response.Content.Headers.GetValues("Content-Disposition").First();
            Assert.Contains("attachment;", contentDisposition);
            Assert.Contains($"filename=\"{releaseFile.File.Filename}\";", contentDisposition);

            var responseStream = await response.Content.ReadAsStreamAsync();
            var responseStreamReader = new StreamReader(responseStream);
            var responseContent = await responseStreamReader.ReadToEndAsync();
            Assert.Equal("test file contents", responseContent);
        }

        [Fact]
        public async Task DownloadDataSetFile_ReleaseFileDoesNotExist()
        {
            var response = await fixture.CreateClient().GetAsync($"/api/data-set-files/{Guid.NewGuid()}/download");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DownloadDataSetFile_NotPublished()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(DataFixture.DefaultFile(FileType.Data));

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile("test file contents");

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var response = await fixture
                .CreateClient()
                .GetAsync($"/api/data-set-files/{releaseFile.File.DataSetFileId}/download");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    public class ListSitemapItemsTests(DataSetFilesControllerTestsFixture fixture)
        : DataSetFilesControllerTests(fixture)
    {
        [Fact]
        public async Task ListSitemapItems()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithPublicApiDataSetId(Guid.NewGuid())
                .WithPublicApiDataSetVersion(major: 1, minor: 0)
                .WithFile(
                    DataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileMeta(
                            DataFixture
                                .DefaultDataSetFileMeta()
                                .WithTimePeriodRange(
                                    DataFixture
                                        .DefaultTimePeriodRangeMeta()
                                        .WithStart("2000", TimeIdentifier.CalendarYear)
                                        .WithEnd("2001", TimeIdentifier.CalendarYear)
                                )
                        )
                );

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """"
                column_1,column_2,column_3
                1,2,3
                2,"3,4",5
                3,"""4",5
                4,,6
                5,6,7
                6,7,8
                """"
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var response = await InvokeListSitemapItems();

            var sitemapItems = response.AssertOk<List<DataSetSitemapItemViewModel>>();

            var item = Assert.Single(sitemapItems);
            Assert.Equal(releaseFile.File.DataSetFileId!.Value.ToString(), item.Id);
            Assert.Equal(releaseFile.Published, item.LastModified);
        }

        private async Task<HttpResponseMessage> InvokeListSitemapItems()
        {
            return await fixture.CreateClient().GetAsync("/api/data-set-files/sitemap-items");
        }
    }

    public class GetDataSetFileTests(DataSetFilesControllerTestsFixture fixture) : DataSetFilesControllerTests(fixture)
    {
        [Fact]
        public async Task FetchDataSetDetails_Success()
        {
            Organisation publishingOrganisation = DataFixture.DefaultOrganisation().WithTitle("Skills England");

            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases([
                    DataFixture
                        .DefaultRelease()
                        .WithVersions([
                            DataFixture
                                .DefaultReleaseVersion()
                                .WithPublished(DateTimeOffset.Parse("2026-01-01T09:30:00 +00:00"))
                                .WithPublishedDisplayDate(DateTimeOffset.Parse("2025-02-15T09:30:00 +00:00"))
                                .WithPublishingOrganisations([publishingOrganisation]),
                        ]),
                ])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithPublicApiDataSetId(Guid.NewGuid())
                .WithPublicApiDataSetVersion(major: 1, minor: 0)
                .WithFile(
                    DataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileMeta(
                            DataFixture
                                .DefaultDataSetFileMeta()
                                .WithTimePeriodRange(
                                    DataFixture
                                        .DefaultTimePeriodRangeMeta()
                                        .WithStart("2000", TimeIdentifier.CalendarYear)
                                        .WithEnd("2001", TimeIdentifier.CalendarYear)
                                )
                        )
                );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """"
                column_1,column_2,column_3
                1,2,3
                2,"3,4",5
                3,"""4",5
                4,,6
                5,6,7
                6,7,8
                """"
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            // Check the raw JSON property names, as the frontend relies on this casing
            // and deserialising into the view model is case-insensitive
            var json = JObject.Parse(await response.Content.ReadAsStringAsync());
            var organisationJson = Assert.IsType<JObject>(
                Assert.Single(Assert.IsType<JArray>(json["release"]?["publishingOrganisations"]))
            );
            Assert.Equal(["id", "title"], organisationJson.Properties().Select(p => p.Name).ToArray());

            Assert.Equal(releaseFile.Name, viewModel.Title);
            Assert.Equal(releaseFile.Summary, viewModel.Summary);

            var file = releaseFile.File;

            Assert.Equal(file.Id, viewModel.File.Id);
            Assert.Equal(file.Filename, viewModel.File.Name);
            Assert.Equal(file.DisplaySize(), viewModel.File.Size);
            Assert.Equal(file.SubjectId, viewModel.File.SubjectId);

            Assert.Equal(releaseFile.ReleaseVersion.Id, viewModel.Release.Id);
            Assert.Equal(releaseFile.ReleaseVersion.Release.Title, viewModel.Release.Title);
            Assert.Equal(releaseFile.ReleaseVersion.Release.Slug, viewModel.Release.Slug);
            Assert.Equal(releaseFile.ReleaseVersion.Type, viewModel.Release.Type);
            Assert.True(viewModel.Release.IsLatestPublishedRelease);
            Assert.False(viewModel.Release.IsSuperseded);
            Assert.Equal(releaseFile.ReleaseVersion.PublishedDisplayDate, viewModel.Release.Published);

            Assert.Equal(publication.Id, viewModel.Release.Publication.Id);
            Assert.Equal(publication.Title, viewModel.Release.Publication.Title);
            Assert.Equal(publication.Slug, viewModel.Release.Publication.Slug);
            Assert.Equal(publication.Theme.Title, viewModel.Release.Publication.ThemeTitle);

            var organisation = Assert.Single(viewModel.Release.PublishingOrganisations);
            Assert.Equal(publishingOrganisation.Id, organisation.Id);
            Assert.Equal(publishingOrganisation.Title, organisation.Title);

            Assert.NotNull(viewModel.Api);
            Assert.Equal(releaseFile.PublicApiDataSetId, viewModel.Api.Id);
            Assert.Equal(
                $"{releaseFile.PublicApiDataSetVersion!.Major}.{releaseFile.PublicApiDataSetVersion.Minor}",
                viewModel.Api.Version
            );

            Assert.Equal(
                [
                    GeographicLevel.Country.GetEnumLabel(),
                    GeographicLevel.LocalAuthority.GetEnumLabel(),
                    GeographicLevel.LocalAuthorityDistrict.GetEnumLabel(),
                ],
                viewModel.File.Meta.GeographicLevels
            );

            var dataSetFileMeta = file.DataSetFileMeta!;

            Assert.Equal(releaseFile.File.DataSetFileMeta!.NumDataFileRows, viewModel.File.Meta.NumDataFileRows);

            Assert.Equal(
                new DataSetFileTimePeriodRangeViewModel
                {
                    From = TimePeriodLabelFormatter.Format("2000", TimeIdentifier.CalendarYear),
                    To = TimePeriodLabelFormatter.Format("2001", TimeIdentifier.CalendarYear),
                },
                viewModel.File.Meta.TimePeriodRange
            );

            Assert.Equal(dataSetFileMeta.Filters.Select(f => f.Label).ToList(), viewModel.File.Meta.Filters);

            Assert.Equal(dataSetFileMeta.Indicators.Select(i => i.Label).ToList(), viewModel.File.Meta.Indicators);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Headers.Count);
            viewModel.File.DataCsvPreview.Headers.AssertDeepEqualTo(["column_1", "column_2", "column_3"]);

            Assert.Equal(5, viewModel.File.DataCsvPreview.Rows.Count);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Rows[0].Count);
            viewModel.File.DataCsvPreview.Rows[0].AssertDeepEqualTo(["1", "2", "3"]);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Rows[1].Count);
            viewModel.File.DataCsvPreview.Rows[1].AssertDeepEqualTo(["2", "3,4", "5"]);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Rows[2].Count);
            viewModel.File.DataCsvPreview.Rows[2].AssertDeepEqualTo(["3", "\"4", "5"]);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Rows[3].Count);
            viewModel.File.DataCsvPreview.Rows[3].AssertDeepEqualTo(["4", "", "6"]);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Rows[4].Count);
            viewModel.File.DataCsvPreview.Rows[4].AssertDeepEqualTo(["5", "6", "7"]);
        }

        [Fact]
        public async Task FetchCsvWithSingleDataRow_Success()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(
                    DataFixture.DefaultFile(FileType.Data).WithDataSetFileMeta(DataFixture.DefaultDataSetFileMeta())
                );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1,column_2,column_3
                1,2,3
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            Assert.Equal(releaseFile.Name, viewModel.Title);
            Assert.Equal(releaseFile.Summary, viewModel.Summary);

            Assert.Equal(3, viewModel.File.DataCsvPreview.Headers.Count);
            viewModel.File.DataCsvPreview.Headers.AssertDeepEqualTo(["column_1", "column_2", "column_3"]);

            var row = Assert.Single(viewModel.File.DataCsvPreview.Rows);
            Assert.Equal(3, row.Count);
            row.AssertDeepEqualTo(["1", "2", "3"]);
        }

        [Fact]
        public async Task FetchDataSetFiltersOrdered_Success()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            var filter1Id = Guid.NewGuid();
            var filter2Id = Guid.NewGuid();
            var filter3Id = Guid.NewGuid();

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFilterSequence([
                    new FilterSequenceEntry(filter1Id, []),
                    new FilterSequenceEntry(filter2Id, []),
                    new FilterSequenceEntry(filter3Id, []),
                ])
                .WithFile(
                    DataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileMeta(
                            DataFixture
                                .DefaultDataSetFileMeta()
                                .WithFilters([
                                    new FilterMeta
                                    {
                                        Id = filter3Id,
                                        Label = "Filter 3",
                                        ColumnName = "filter_3",
                                    },
                                    new FilterMeta
                                    {
                                        Id = filter1Id,
                                        Label = "Filter 1",
                                        ColumnName = "filter_1",
                                    },
                                    new FilterMeta
                                    {
                                        Id = filter2Id,
                                        Label = "Filter 2",
                                        ColumnName = "filter_2",
                                    },
                                ])
                        )
                );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1
                1
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            Assert.Equal(3, viewModel.File.Meta.Filters.Count);
            Assert.Equal("Filter 1", viewModel.File.Meta.Filters[0]);
            Assert.Equal("Filter 2", viewModel.File.Meta.Filters[1]);
            Assert.Equal("Filter 3", viewModel.File.Meta.Filters[2]);
        }

        [Fact]
        public async Task FetchDataSetIndicatorsOrdered_Success()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            var indicator1Id = Guid.NewGuid();
            var indicator2Id = Guid.NewGuid();
            var indicator3Id = Guid.NewGuid();
            var indicator4Id = Guid.NewGuid();

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithIndicatorSequence([
                    new IndicatorGroupSequenceEntry(Guid.NewGuid(), [indicator1Id]),
                    new IndicatorGroupSequenceEntry(Guid.NewGuid(), [indicator2Id]),
                    new IndicatorGroupSequenceEntry(Guid.NewGuid(), [indicator3Id, indicator4Id]),
                ])
                .WithFile(
                    DataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileMeta(
                            DataFixture
                                .DefaultDataSetFileMeta()
                                .WithIndicators([
                                    new IndicatorMeta
                                    {
                                        Id = indicator3Id,
                                        Label = "Indicator 3",
                                        ColumnName = "indicator_3",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = indicator2Id,
                                        Label = "Indicator 2",
                                        ColumnName = "indicator_2",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = indicator1Id,
                                        Label = "Indicator 1",
                                        ColumnName = "indicator_1",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = indicator4Id,
                                        Label = "Indicator 4",
                                        ColumnName = "indicator_4",
                                    },
                                ])
                        )
                );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1
                1
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            Assert.Equal(4, viewModel.File.Meta.Indicators.Count);
            Assert.Equal("Indicator 1", viewModel.File.Meta.Indicators[0]);
            Assert.Equal("Indicator 2", viewModel.File.Meta.Indicators[1]);
            Assert.Equal("Indicator 3", viewModel.File.Meta.Indicators[2]);
            Assert.Equal("Indicator 4", viewModel.File.Meta.Indicators[3]);
        }

        [Fact]
        public async Task FetchVariables_Success()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(
                    DataFixture
                        .DefaultFile(FileType.Data)
                        .WithDataSetFileMeta(
                            DataFixture
                                .DefaultDataSetFileMeta()
                                .WithFilters([
                                    new FilterMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Filter 1",
                                        ColumnName = "A_filter_1",
                                        Hint = "hint",
                                    },
                                    new FilterMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Filter 2",
                                        ColumnName = "G_filter_2",
                                    },
                                    new FilterMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Filter 3",
                                        ColumnName = "C_filter_3",
                                        Hint = "Another hint",
                                    },
                                ])
                                .WithIndicators([
                                    new IndicatorMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Indicator 3",
                                        ColumnName = "B_indicator_3",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Indicator 2",
                                        ColumnName = "E_indicator_2",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Indicator 1",
                                        ColumnName = "D_indicator_1",
                                    },
                                    new IndicatorMeta
                                    {
                                        Id = Guid.NewGuid(),
                                        Label = "Indicator 4",
                                        ColumnName = "F_indicator_4",
                                    },
                                ])
                        )
                );

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1
                1
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            Assert.Equal(7, viewModel.File.Variables.Count);
            Assert.Equal("A_filter_1", viewModel.File.Variables[0].Value);
            Assert.Equal("Filter 1 - hint", viewModel.File.Variables[0].Label);
            Assert.Equal("B_indicator_3", viewModel.File.Variables[1].Value);
            Assert.Equal("Indicator 3", viewModel.File.Variables[1].Label);
            Assert.Equal("C_filter_3", viewModel.File.Variables[2].Value);
            Assert.Equal("Filter 3 - Another hint", viewModel.File.Variables[2].Label);
            Assert.Equal("D_indicator_1", viewModel.File.Variables[3].Value);
            Assert.Equal("Indicator 1", viewModel.File.Variables[3].Label);
            Assert.Equal("E_indicator_2", viewModel.File.Variables[4].Value);
            Assert.Equal("Indicator 2", viewModel.File.Variables[4].Label);
            Assert.Equal("F_indicator_4", viewModel.File.Variables[5].Value);
            Assert.Equal("Indicator 4", viewModel.File.Variables[5].Label);
            Assert.Equal("G_filter_2", viewModel.File.Variables[6].Value);
            Assert.Equal("Filter 2", viewModel.File.Variables[6].Label);
        }

        [Fact]
        public async Task FetchDataSetFootnotes_Success()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            Subject subject = DataFixture.DefaultSubject();

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(DataFixture.DefaultFile(FileType.Data).WithSubjectId(subject.Id));

            var statsReleaseVersion = new Data.Model.ReleaseVersion { Id = releaseFile.ReleaseVersionId };

            Footnote footnote1 = DataFixture
                .DefaultFootnote()
                .WithReleaseVersion(statsReleaseVersion)
                .WithSubjects(new List<Subject> { subject });

            var filter = DataFixture.DefaultFilter().WithSubject(subject);

            Footnote footnote2 = DataFixture
                .DefaultFootnote()
                .WithReleaseVersion(statsReleaseVersion)
                .WithFilters(new List<Filter> { filter });

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });
            await fixture
                .GetStatisticsDbContext()
                .AddTestData(context =>
                {
                    context.Footnote.AddRange(footnote1, footnote2);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1
                1
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            var footnotes = viewModel.Footnotes;
            Assert.Equal(2, footnotes.Count);

            Assert.Equal("Footnote 0 :: Content", footnotes[0].Label);
            Assert.Equal("Footnote 1 :: Content", footnotes[1].Label);
        }

        [Fact]
        public async Task NoDataSetFile_ReturnsNotFound()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 1)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(DataFixture.DefaultFile(FileType.Data));

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var response = await GetDataSetFile(Guid.NewGuid());

            response.AssertNotFound();
        }

        [Fact]
        public async Task ReleaseNotPublished_ReturnsNotFound()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)])
                .WithTheme(DataFixture.DefaultTheme());

            ReleaseFile releaseFile = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0])
                .WithFile(DataFixture.DefaultFile(FileType.Data));

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile);
                });

            var response = await GetDataSetFile(releaseFile.File.DataSetFileId!.Value);

            response.AssertNotFound();
        }

        [Fact]
        public async Task AmendmentNotPublished_ReturnsOk()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 2, draftVersion: true)])
                .WithTheme(DataFixture.DefaultTheme());

            File file = DataFixture
                .DefaultFile(FileType.Data)
                .WithDataSetFileMeta(DataFixture.DefaultDataSetFileMeta());

            ReleaseFile releaseFile0 = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[0]) // the previous published version
                .WithFile(file);

            ReleaseFile releaseFile1 = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[1]) // the latest published version
                .WithFile(file);

            ReleaseFile releaseFile2 = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(publication.Releases[0].Versions[2]) // the draft version
                .WithFile(file);

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.AddRange(releaseFile0, releaseFile1, releaseFile2);
                });

            var publicBlobStorageService = fixture.PublicBlobStorageService;

            var formFile = CreateDataCsvFormFile(
                """
                column_1
                1
                """
            );

            await publicBlobStorageService.UploadFile(
                containerName: BlobContainers.PublicReleaseFiles,
                releaseFile1.PublicPath(),
                formFile
            );

            var response = await GetDataSetFile(releaseFile2.File.DataSetFileId!.Value);
            var viewModel = response.AssertOk<DataSetFileViewModel>();

            // Fetches latest published version, not amendment
            Assert.Equal(publication.Releases[0].Versions[1].Id, viewModel.Release.Id);
        }

        [Fact]
        public async Task DataSetFileRemovedOnAmendment_ReturnsNotFound()
        {
            Publication publication = DataFixture
                .DefaultPublication()
                .WithReleases(_ => [DataFixture.DefaultRelease(publishedVersions: 2, draftVersion: false)])
                .WithTheme(DataFixture.DefaultTheme());

            var release = publication.Releases[0];

            File file = DataFixture.DefaultFile(FileType.Data);

            ReleaseFile releaseFile0 = DataFixture
                .DefaultReleaseFile()
                .WithReleaseVersion(release.Versions[0]) // the previous published version
                .WithFile(file);

            // NOTE: No ReleaseFile for release.Versions[1]

            await fixture
                .GetContentDbContext()
                .AddTestData(context =>
                {
                    context.ReleaseFiles.Add(releaseFile0);
                });

            var response = await GetDataSetFile(releaseFile0.File.DataSetFileId!.Value);

            response.AssertNotFound();
        }

        private async Task<HttpResponseMessage> GetDataSetFile(Guid dataSetFileId)
        {
            return await fixture.CreateClient().GetAsync($"/api/data-set-files/{dataSetFileId}");
        }
    }

    private static FormFile CreateDataCsvFormFile(string content)
    {
        var memoryStream = new MemoryStream();
        var writer = new StreamWriter(memoryStream);
        writer.Write(content);
        writer.Flush();
        memoryStream.Position = 0;

        var headerDictionary = new HeaderDictionary { ["ContentType"] = "text/csv" };

        return new FormFile(memoryStream, 0, memoryStream.Length, "id_from_form", "dataCsv.csv")
        {
            Headers = headerDictionary,
        };
    }
}
