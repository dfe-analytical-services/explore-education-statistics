#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Cache;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Cache;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Public.Data;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels.Public.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Chart;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data.Query;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using Semver;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Common.Model.TimeIdentifier;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static Moq.MockBehavior;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using FilterMapping = GovUk.Education.ExploreEducationStatistics.Content.Model.FilterMapping;
using IndicatorMapping = GovUk.Education.ExploreEducationStatistics.Content.Model.IndicatorMapping;
using IReleaseVersionService = GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.IReleaseVersionService;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Data.Model.ReleaseVersion;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class ReplacementServiceTests
{
    private readonly Country _england = new("E92000001", "England");
    private readonly LocalAuthority _derby = new("E06000015", "", "Derby");
    private readonly LocalAuthority _nottingham = new("E06000018", "", "Nottingham");

    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task Replace_ReplacementPlanInvalid()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        var originalLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.Country,
            Country = _england,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };
        var table = new TableBuilderConfiguration
        {
            TableHeaders = new TableHeaders
            {
                ColumnGroups = new List<List<TableHeader>>(),
                Columns = new List<TableHeader>
                {
                    new("2019_CY", TableHeaderType.TimePeriod),
                    new("2020_CY", TableHeaderType.TimePeriod),
                },
                RowGroups = new List<List<TableHeader>>
                {
                    new() { TableHeader.NewLocationHeader(GeographicLevel.Country, originalLocation.Id.ToString()) },
                },
                Rows = new List<TableHeader>(),
            },
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = [],
                Indicators = [],
                LocationIds = [originalLocation.Id],
                TimePeriod = timePeriod,
            },
            Table = table,
            ReleaseVersion = releaseVersion,
        };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile);

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(new List<(int Year, TimeIdentifier TimeIdentifier)>());

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Location.AddRange(originalLocation);
            await statisticsDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(timePeriodService);

            result.AssertBadRequest(ReplacementMustBeValid);
        }
    }

    [Fact]
    public async Task Replace_ReplacementImportNotComplete()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = originalFile,
            Summary = "Original data set guidance",
        };

        var replacementReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = replacementFile,
            Summary = null,
        };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem1 },
        };

        var originalFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem2 },
        };

        var replacementFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem1 },
        };

        var replacementFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem2 },
        };

        var originalFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup1 },
        };

        var originalFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup2 },
        };

        var replacementFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup1 },
        };

        var replacementFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup2 },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var location = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };
        var observationForLocationOriginal = new Observation
        {
            Id = Guid.NewGuid(),
            SubjectId = originalReleaseSubject.SubjectId,
            Location = location,
        };
        var observationForLocationReplacement = new Observation
        {
            Id = Guid.NewGuid(),
            SubjectId = replacementReleaseSubject.SubjectId,
            Location = location,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = new[] { originalFilterItem1.Id, originalFilterItem2.Id },
                Indicators = new[] { originalIndicator.Id },
                LocationIds = ListOf(location.Id),
                TimePeriod = timePeriod,
            },
            Table = new TableBuilderConfiguration
            {
                TableHeaders = new TableHeaders
                {
                    ColumnGroups = new List<List<TableHeader>>
                    {
                        new() { TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, location.Id.ToString()) },
                    },
                    Columns = new List<TableHeader>
                    {
                        new("2019_CY", TableHeaderType.TimePeriod),
                        new("2020_CY", TableHeaderType.TimePeriod),
                    },
                    RowGroups = new List<List<TableHeader>>
                    {
                        new()
                        {
                            new TableHeader(originalFilterItem1.Id.ToString(), TableHeaderType.Filter),
                            new TableHeader(originalFilterItem2.Id.ToString(), TableHeaderType.Filter),
                        },
                    },
                    Rows = new List<TableHeader> { new(originalIndicator.Id.ToString(), TableHeaderType.Indicator) },
                },
            },
            Charts = new List<IChart>
            {
                new LineChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>
                    {
                        {
                            "major",
                            new ChartAxisConfiguration
                            {
                                DataSets = new List<ChartDataSet>
                                {
                                    new()
                                    {
                                        Filters = new List<Guid> { originalFilterItem1.Id },
                                        Indicator = originalIndicator.Id,
                                        Location = new ChartDataSetLocation
                                        {
                                            Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                            Value = location.Id,
                                        },
                                    },
                                },
                            }
                        },
                    },
                    Legend = new ChartLegend
                    {
                        Items = new List<ChartLegendItem>
                        {
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = location.Id,
                                    },
                                },
                            },
                        },
                    },
                },
            },
            ReleaseVersion = releaseVersion,
        };

        var footnoteForFilter = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter",
            filterFootnotes: new List<FilterFootnote>
            {
                new() { FilterId = originalFilter1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForFilterGroup = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter group",
            filterGroupFootnotes: new List<FilterGroupFootnote>
            {
                new() { FilterGroupId = originalFilterGroup1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForFilterItem = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter item",
            filterItemFootnotes: new List<FilterItemFootnote>
            {
                new() { FilterItemId = originalFilterItem1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForIndicator = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter item",
            indicatorFootnotes: new List<IndicatorFootnote>
            {
                new() { IndicatorId = originalIndicator.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForSubject = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Subject",
            subject: originalReleaseSubject.Subject
        );

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var dataImport = new DataImport { FileId = replacementFile.Id, Status = DataImportStatus.STAGE_2 };

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.Add(dataBlockVersion);
            contentDbContext.DataImports.Add(dataImport);
            contentDbContext.DataSetMappings.Add(
                _fixture
                    .DefaultDataSetMapping()
                    .WithOriginalDataFile(originalFile)
                    .WithReplacementDataFile(replacementFile)
                    .WithFilterMappings(
                        new Dictionary<Guid, FilterMapping>
                        {
                            {
                                originalFilter1.Id,
                                CreateFilterMapping(
                                    original: originalFilter1,
                                    replacement: replacementFilter1,
                                    filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                                    {
                                        {
                                            originalFilterGroup1.Id,
                                            CreateFilterGroupMapping(
                                                original: originalFilterGroup1,
                                                replacement: replacementFilterGroup1,
                                                filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                                {
                                                    {
                                                        originalFilterItem1.Id,
                                                        new FilterItemMapping
                                                        {
                                                            OriginalId = originalFilterItem1.Id,
                                                            OriginalLabel = originalFilterItem1.Label,
                                                            ReplacementId = replacementFilterItem1.Id,
                                                            ReplacementLabel = replacementFilterItem1.Label,
                                                        }
                                                    },
                                                }
                                            )
                                        },
                                    }
                                )
                            },
                            {
                                originalFilter2.Id,
                                CreateFilterMapping(
                                    original: originalFilter2,
                                    replacement: replacementFilter2,
                                    filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                                    {
                                        {
                                            originalFilterGroup2.Id,
                                            CreateFilterGroupMapping(
                                                original: originalFilterGroup2,
                                                replacement: replacementFilterGroup2,
                                                filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                                {
                                                    {
                                                        originalFilterItem2.Id,
                                                        new FilterItemMapping
                                                        {
                                                            OriginalId = originalFilterItem2.Id,
                                                            OriginalLabel = originalFilterItem2.Label,
                                                            ReplacementId = replacementFilterItem2.Id,
                                                            ReplacementLabel = replacementFilterItem2.Label,
                                                        }
                                                    },
                                                }
                                            )
                                        },
                                    }
                                )
                            },
                        }
                    )
            );
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(
                originalFilter1,
                originalFilter2,
                replacementFilter1,
                replacementFilter2
            );
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(location);
            statisticsDbContext.Observation.AddRange(observationForLocationOriginal, observationForLocationReplacement);
            statisticsDbContext.Footnote.AddRange(
                footnoteForFilter,
                footnoteForFilterGroup,
                footnoteForFilterItem,
                footnoteForIndicator,
                footnoteForSubject
            );
            await statisticsDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            result.AssertBadRequest(ReplacementImportMustBeComplete);

            VerifyAllMocks(timePeriodService, releaseFileRepository);
        }
    }

    [Fact]
    public async Task Replace_LinkedFilesForReplacementNotFound()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();
        var originalFileId = Guid.NewGuid();

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFileId))
            .ReturnsAsync(new NotFoundResult());

        var contentDbContextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            await contentDbContext.SaveChangesAsync();
        }

        var statisticsDbContextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                releaseFileRepository: releaseFileRepository.Object
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFileId
            );

            result.AssertNotFound();
        }
    }

    [Fact]
    public async Task Replace_FileIsLinkedToPublicApiDataSet_Success()
    {
        DataSet dataSet = _fixture.DefaultDataSet();

        DataSetVersion dataSetVersion = _fixture
            .DefaultDataSetVersion()
            .WithVersionNumber(major: 1, minor: 1, patch: 1)
            .WithDataSet(dataSet);

        Content.Model.ReleaseVersion releaseVersion = _fixture.DefaultReleaseVersion();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        File replacementFile = _fixture
            .DefaultFile()
            .WithSubjectId(replacementReleaseSubject.SubjectId)
            .WithType(FileType.Data);

        File originalFile = _fixture
            .DefaultFile()
            .WithReplacedBy(replacementFile)
            .WithSubjectId(originalReleaseSubject.SubjectId)
            .WithType(FileType.Data);

        replacementFile.Replacing = originalFile;

        var (originalReleaseFile, replacementReleaseFile) = _fixture
            .DefaultReleaseFile()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(
                0,
                rv =>
                    rv.SetFile(originalFile)
                        .SetPublicApiDataSetId(dataSet.Id)
                        .SetPublicApiDataSetVersion(dataSetVersion.SemVersion())
            )
            .ForIndex(
                1,
                rv =>
                {
                    rv.SetFile(replacementFile)
                        .SetPublicApiDataSetId(dataSet.Id)
                        .SetPublicApiDataSetVersion(dataSetVersion.SemVersion());
                }
            )
            .GenerateTuple2();

        var replacementDataImport = _fixture
            .DefaultDataImport()
            .WithFile(replacementFile)
            .WithStatus(DataImportStatus.COMPLETE);

        var dataSetVersionService = new Mock<IDataSetVersionService>(Strict);
        dataSetVersionService
            .Setup(mock =>
                mock.GetDataSetVersion(
                    originalReleaseFile.PublicApiDataSetId!.Value,
                    It.IsAny<SemVersion>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(dataSetVersion);

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(new List<(int Year, TimeIdentifier TimeIdentifier)>());

        var apiDataSetVersionMappingService = new Mock<IDataSetVersionMappingService>(Strict);
        apiDataSetVersionMappingService
            .Setup(service => service.GetMappingStatus(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new MappingStatusViewModel
                {
                    FiltersComplete = true,
                    LocationsComplete = true,
                    IndicatorsComplete = true,
                    HasDeletionChanges = false,
                    FiltersHaveMajorChange = false,
                    LocationsHaveMajorChange = false,
                    IndicatorsHaveMajorChange = false,
                }
            );

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync(Unit.Instance);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(
                _fixture
                    .DefaultDataSetMapping()
                    .WithOriginalDataFile(originalFile)
                    .WithReplacementDataFile(replacementFile)
            );
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object,
                    dataSetVersionService: dataSetVersionService.Object,
                    apiDataSetVersionMappingService: apiDataSetVersionMappingService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(timePeriodService, dataSetVersionService, apiDataSetVersionMappingService);
            result.AssertRight();
        }
    }

    [Fact]
    public async Task Replace()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = originalFile,
            Summary = "Original data set guidance",
        };

        var replacementReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = replacementFile,
            Summary = null,
        };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem1 },
        };

        var originalFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem2 },
        };

        var replacementFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem1 },
        };

        var replacementFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem2 },
        };

        var originalFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup1 },
        };

        var originalFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup2 },
        };

        var replacementFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup1 },
        };

        var replacementFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup2 },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var originalLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };
        var observationForOriginalLocation = new Observation
        {
            SubjectId = originalReleaseSubject.SubjectId,
            Location = originalLocation,
        };

        var replacementLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            Country = _england,
            LocalAuthority = _derby,
        };
        var observationForReplacementLocation = new Observation
        {
            SubjectId = replacementReleaseSubject.SubjectId,
            Location = replacementLocation,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = new[] { originalFilterItem1.Id, originalFilterItem2.Id },
                Indicators = new[] { originalIndicator.Id },
                LocationIds = ListOf(originalLocation.Id),
                TimePeriod = timePeriod,
                FilterHierarchiesOptions = null, // it is null by default, but included to be visible to you, dear test reader
            },
            Table = new TableBuilderConfiguration
            {
                TableHeaders = new TableHeaders
                {
                    ColumnGroups = new List<List<TableHeader>>
                    {
                        new()
                        {
                            TableHeader.NewLocationHeader(
                                GeographicLevel.LocalAuthority,
                                originalLocation.Id.ToString()
                            ),
                        },
                    },
                    Columns = new List<TableHeader>
                    {
                        new("2019_CY", TableHeaderType.TimePeriod),
                        new("2020_CY", TableHeaderType.TimePeriod),
                    },
                    RowGroups = new List<List<TableHeader>>
                    {
                        new()
                        {
                            new TableHeader(originalFilterItem1.Id.ToString(), TableHeaderType.Filter),
                            new TableHeader(originalFilterItem2.Id.ToString(), TableHeaderType.Filter),
                        },
                    },
                    Rows = new List<TableHeader> { new(originalIndicator.Id.ToString(), TableHeaderType.Indicator) },
                },
            },
            Charts = new List<IChart>
            {
                new LineChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>
                    {
                        {
                            "major",
                            new ChartAxisConfiguration
                            {
                                DataSets = new List<ChartDataSet>
                                {
                                    new()
                                    {
                                        Filters = new List<Guid> { originalFilterItem1.Id },
                                        Indicator = originalIndicator.Id,
                                        Location = new ChartDataSetLocation
                                        {
                                            Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                            Value = originalLocation.Id,
                                        },
                                    },
                                },
                            }
                        },
                    },
                    Legend = new ChartLegend
                    {
                        Items = new List<ChartLegendItem>
                        {
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation.Id,
                                    },
                                },
                            },
                        },
                    },
                },
            },
            ReleaseVersion = releaseVersion,
        };

        var footnoteForFilter = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter",
            filterFootnotes: new List<FilterFootnote>
            {
                new() { FilterId = originalFilter1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForFilterGroup = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter group",
            filterGroupFootnotes: new List<FilterGroupFootnote>
            {
                new() { FilterGroupId = originalFilterGroup1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForFilterItem = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter item",
            filterItemFootnotes: new List<FilterItemFootnote>
            {
                new() { FilterItemId = originalFilterItem1.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForIndicator = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Filter item",
            indicatorFootnotes: new List<IndicatorFootnote>
            {
                new() { IndicatorId = originalIndicator.Id, SubjectId = originalReleaseSubject.Subject.Id },
            }
        );

        var footnoteForSubject = CreateFootnote(
            statsReleaseVersion,
            "Test footnote for Subject",
            subject: originalReleaseSubject.Subject
        );

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter1.Id,
                        CreateFilterMapping(
                            original: originalFilter1,
                            replacement: replacementFilter1,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup1.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup1,
                                        replacement: replacementFilterGroup1,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem1.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem1.Id,
                                                    OriginalLabel = originalFilterItem1.Label,
                                                    ReplacementId = replacementFilterItem1.Id,
                                                    ReplacementLabel = replacementFilterItem1.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                    {
                        originalFilter2.Id,
                        CreateFilterMapping(
                            original: originalFilter2,
                            replacement: replacementFilter2,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup2.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup2,
                                        replacement: replacementFilterGroup2,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem2.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem2.Id,
                                                    OriginalLabel = originalFilterItem2.Label,
                                                    ReplacementId = replacementFilterItem2.Id,
                                                    ReplacementLabel = replacementFilterItem2.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            )
            .WithLocationMappings(
                new Dictionary<Guid, LocationMapping>
                {
                    { originalLocation.Id, CreateLocationMapping(originalLocation, replacementLocation) },
                }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.Add(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.Add(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(
                originalFilter1,
                originalFilter2,
                replacementFilter1,
                replacementFilter2
            );
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(originalLocation, replacementLocation);
            statisticsDbContext.Observation.AddRange(observationForOriginalLocation, observationForReplacementLocation);
            statisticsDbContext.Footnote.AddRange(
                footnoteForFilter,
                footnoteForFilterGroup,
                footnoteForFilterItem,
                footnoteForIndicator,
                footnoteForSubject
            );
            await statisticsDbContext.SaveChangesAsync();
        }

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);
        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object,
                    releaseFileRepository: releaseFileRepository.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            result.AssertRight();

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            // Check that the original file was unlinked from the replacement before the mock call to remove it.
            var originalFileUpdated = await contentDbContext.Files.FindAsync(originalFile.Id);
            Assert.NotNull(originalFileUpdated);
            Assert.Null(originalFileUpdated.ReplacedById);

            // Check that the replacement file was unlinked from the original.
            var replacementFileUpdated = await contentDbContext.Files.FindAsync(replacementFile.Id);
            Assert.NotNull(replacementFileUpdated);
            Assert.Null(replacementFileUpdated.ReplacingId);

            var replacedDataBlock = await contentDbContext.DataBlockVersions.FirstAsync(db =>
                db.Id == dataBlockVersion.Id
            );
            Assert.Equal(dataBlockVersion.Name, replacedDataBlock.Name);
            Assert.Equal(replacementReleaseSubject.SubjectId, replacedDataBlock.Query.SubjectId);

            Assert.Single(replacedDataBlock.Query.Indicators);
            Assert.Equal(replacementIndicator.Id, replacedDataBlock.Query.Indicators.First());

            var replacedFilterItemIds = replacedDataBlock.Query.GetFilterItemIds().ToList(); // all filterItems including those in FilterHierarchiesOptions
            Assert.Equal(2, replacedFilterItemIds.Count);
            Assert.Equal(2, replacedDataBlock.Query.GetNonHierarchicalFilterItemIds().Count()); // all filter items for the query are in `Filters` - there are no hierarchical filter items in the query
            Assert.Equal(replacementFilterItem1.Id, replacedFilterItemIds[0]);
            Assert.Equal(replacementFilterItem2.Id, replacedFilterItemIds[1]);

            Assert.Null(replacedDataBlock.Query.FilterHierarchiesOptions);

            var replacedLocationId = Assert.Single(replacedDataBlock.Query.LocationIds);
            Assert.Equal(replacementLocation.Id, replacedLocationId);

            Assert.NotNull(replacedDataBlock.Query.TimePeriod);
            timePeriod.AssertDeepEqualTo(replacedDataBlock.Query.TimePeriod);

            Assert.Equal(2, replacedDataBlock.Table.TableHeaders.Columns.Count);
            Assert.Equal(TableHeaderType.TimePeriod, replacedDataBlock.Table.TableHeaders.Columns.First().Type);
            Assert.Equal("2019_CY", replacedDataBlock.Table.TableHeaders.Columns.First().Value);
            Assert.Equal(TableHeaderType.TimePeriod, replacedDataBlock.Table.TableHeaders.Columns.ElementAt(1).Type);
            Assert.Equal("2020_CY", replacedDataBlock.Table.TableHeaders.Columns.ElementAt(1).Value);
            Assert.Single(replacedDataBlock.Table.TableHeaders.ColumnGroups);
            Assert.Single(replacedDataBlock.Table.TableHeaders.ColumnGroups.First());
            Assert.Equal(
                TableHeaderType.Location,
                replacedDataBlock.Table.TableHeaders.ColumnGroups.First().First().Type
            );
            Assert.Equal(
                replacementLocation.Id.ToString(),
                replacedDataBlock.Table.TableHeaders.ColumnGroups.First().First().Value
            );
            Assert.Single(replacedDataBlock.Table.TableHeaders.Rows);
            Assert.Equal(TableHeaderType.Indicator, replacedDataBlock.Table.TableHeaders.Rows.First().Type);
            Assert.Equal(replacementIndicator.Id.ToString(), replacedDataBlock.Table.TableHeaders.Rows.First().Value);

            Assert.Single(replacedDataBlock.Table.TableHeaders.RowGroups);
            var replacementRowGroup = replacedDataBlock.Table.TableHeaders.RowGroups.First().ToList();
            Assert.Equal(2, replacementRowGroup.Count);
            Assert.Equal(TableHeaderType.Filter, replacementRowGroup[0].Type);
            Assert.Equal(replacementFilterItem1.Id.ToString(), replacementRowGroup[0].Value);
            Assert.Equal(TableHeaderType.Filter, replacementRowGroup[1].Type);
            Assert.Equal(replacementFilterItem2.Id.ToString(), replacementRowGroup[1].Value);

            var chartMajorAxis = replacedDataBlock.Charts[0].Axes?["major"];
            Assert.NotNull(chartMajorAxis);
            var dataSet = Assert.Single(chartMajorAxis.DataSets);
            Assert.NotNull(dataSet);
            Assert.Single(dataSet.Filters);
            Assert.Equal(replacementFilterItem1.Id, dataSet.Filters[0]);
            Assert.Equal(replacementIndicator.Id, dataSet.Indicator);
            Assert.NotNull(dataSet.Location);
            Assert.Equal(replacementLocation.Id, dataSet.Location.Value);

            var chartLegendItems = replacedDataBlock.Charts[0].Legend?.Items;
            Assert.NotNull(chartLegendItems);
            var chartLegendItem = Assert.Single(chartLegendItems);
            Assert.NotNull(chartLegendItem);
            var filter = Assert.Single(chartLegendItem.DataSet.Filters);
            Assert.Equal(replacementFilterItem1.Id, filter);
            Assert.Equal(replacementIndicator.Id, chartLegendItem.DataSet.Indicator);
            Assert.NotNull(chartLegendItem.DataSet.Location);
            Assert.Equal(replacementLocation.Id, chartLegendItem.DataSet.Location.Value);

            var replacedFootnoteForFilter = await GetFootnoteById(statisticsDbContext, footnoteForFilter.Id);
            Assert.NotNull(replacedFootnoteForFilter);
            Assert.Equal(footnoteForFilter.Content, replacedFootnoteForFilter.Content);
            Assert.Single(replacedFootnoteForFilter.Filters);
            Assert.Empty(replacedFootnoteForFilter.FilterGroups);
            Assert.Empty(replacedFootnoteForFilter.FilterItems);
            Assert.Empty(replacedFootnoteForFilter.Indicators);
            Assert.Empty(replacedFootnoteForFilter.Subjects);

            Assert.Equal(replacementFilter1.Id, replacedFootnoteForFilter.Filters.First().FilterId);
            Assert.Equal(replacementReleaseSubject.SubjectId, replacedFootnoteForFilter.Filters.First().SubjectId);

            var replacedFootnoteForFilterGroup = await GetFootnoteById(statisticsDbContext, footnoteForFilterGroup.Id);
            Assert.NotNull(replacedFootnoteForFilterGroup);
            Assert.Equal(footnoteForFilterGroup.Content, replacedFootnoteForFilterGroup.Content);
            Assert.Single(replacedFootnoteForFilterGroup.FilterGroups);
            Assert.Empty(replacedFootnoteForFilterGroup.Filters);
            Assert.Single(replacedFootnoteForFilterGroup.FilterGroups);
            Assert.Empty(replacedFootnoteForFilterGroup.FilterItems);
            Assert.Empty(replacedFootnoteForFilterGroup.Indicators);
            Assert.Empty(replacedFootnoteForFilterGroup.Subjects);

            Assert.Equal(replacementFilterGroup1.Id, replacedFootnoteForFilterGroup.FilterGroups.First().FilterGroupId);
            Assert.Equal(replacementFilter1.Id, replacedFootnoteForFilterGroup.FilterGroups.First().FilterId);
            Assert.Equal(
                replacementReleaseSubject.SubjectId,
                replacedFootnoteForFilterGroup.FilterGroups.First().SubjectId
            );

            var replacedFootnoteForFilterItem = await GetFootnoteById(statisticsDbContext, footnoteForFilterItem.Id);
            Assert.NotNull(replacedFootnoteForFilterItem);
            Assert.Equal(footnoteForFilterItem.Content, replacedFootnoteForFilterItem.Content);
            Assert.Empty(replacedFootnoteForFilterItem.Filters);
            Assert.Empty(replacedFootnoteForFilterItem.FilterGroups);
            Assert.Single(replacedFootnoteForFilterItem.FilterItems);
            Assert.Empty(replacedFootnoteForFilterItem.Indicators);
            Assert.Empty(replacedFootnoteForFilterItem.Subjects);

            Assert.Equal(replacementFilterItem1.Id, replacedFootnoteForFilterItem.FilterItems.First().FilterItemId);
            Assert.Equal(replacementFilterGroup1.Id, replacedFootnoteForFilterItem.FilterItems.First().FilterGroupId);
            Assert.Equal(replacementFilter1.Id, replacedFootnoteForFilterItem.FilterItems.First().FilterId);
            Assert.Equal(
                replacementReleaseSubject.SubjectId,
                replacedFootnoteForFilterItem.FilterItems.First().SubjectId
            );

            var replacedFootnoteForIndicator = await GetFootnoteById(statisticsDbContext, footnoteForIndicator.Id);
            Assert.NotNull(replacedFootnoteForIndicator);
            Assert.Equal(footnoteForIndicator.Content, replacedFootnoteForIndicator.Content);
            Assert.Empty(replacedFootnoteForIndicator.Filters);
            Assert.Empty(replacedFootnoteForIndicator.FilterGroups);
            Assert.Empty(replacedFootnoteForIndicator.FilterItems);
            Assert.Single(replacedFootnoteForIndicator.Indicators);
            Assert.Empty(replacedFootnoteForIndicator.Subjects);

            Assert.Equal(replacementIndicator.Id, replacedFootnoteForIndicator.Indicators.First().IndicatorId);
            Assert.Equal(
                replacementIndicatorGroup.Id,
                replacedFootnoteForIndicator.Indicators.First().IndicatorGroupId
            );
            Assert.Equal(
                replacementReleaseSubject.SubjectId,
                replacedFootnoteForIndicator.Indicators.First().SubjectId
            );

            var replacedFootnoteForSubject = await GetFootnoteById(statisticsDbContext, footnoteForSubject.Id);
            Assert.NotNull(replacedFootnoteForSubject);
            Assert.Equal(footnoteForSubject.Content, replacedFootnoteForSubject.Content);
            Assert.Empty(replacedFootnoteForSubject.Filters);
            Assert.Empty(replacedFootnoteForSubject.FilterGroups);
            Assert.Empty(replacedFootnoteForSubject.FilterItems);
            Assert.Empty(replacedFootnoteForSubject.Indicators);
            Assert.Single(replacedFootnoteForSubject.Subjects);

            Assert.Equal(replacementReleaseSubject.SubjectId, replacedFootnoteForSubject.Subjects.First().Subject.Id);

            // Check the original data guidance has been retained on the replacement
            var updatedReleaseFile = await contentDbContext.ReleaseFiles.FirstAsync(rf =>
                rf.ReleaseVersionId == releaseVersion.Id && rf.FileId == replacementFile.Id
            );
            Assert.Equal("Original data set guidance", updatedReleaseFile.Summary);

            Assert.Null(updatedReleaseFile.FilterSequence);
            Assert.Null(updatedReleaseFile.IndicatorSequence);
        }
    }

    [Fact]
    public async Task Replace_ReplacesFilterHierarchiesOptions()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFilter1Id = Guid.NewGuid();
        var originalFilter2Id = Guid.NewGuid();

        var originalFilterItem1Id = Guid.NewGuid();
        var originalFilterItem2Id = Guid.NewGuid();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
            FilterHierarchies =
            [
                new DataSetFileFilterHierarchy(
                    FilterIds: [originalFilter1Id, originalFilter2Id],
                    Tiers: [new Dictionary<Guid, List<Guid>> { { originalFilterItem1Id, [originalFilterItem2Id] } }]
                ),
            ],
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = originalFile,
            Summary = "Original data set guidance",
        };

        var replacementReleaseFile = new ReleaseFile
        {
            ReleaseVersion = releaseVersion,
            File = replacementFile,
            Summary = null,
        };

        var originalFilter1 = new Filter
        {
            Id = originalFilter1Id,
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Label = "Default group - not changing",
                    FilterItems = new List<FilterItem>
                    {
                        new() { Id = originalFilterItem1Id, Label = "Test filter item - not changing" },
                    },
                },
            },
        };

        var originalFilter2 = new Filter
        {
            Id = originalFilter2Id,
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Label = "Default group - not changing",
                    FilterItems = new List<FilterItem>
                    {
                        new() { Id = originalFilterItem2Id, Label = "Test filter item - not changing" },
                    },
                },
            },
        };

        var replacementFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Label = "Default group - not changing",
                    FilterItems = new List<FilterItem>
                    {
                        new() { Id = Guid.NewGuid(), Label = "Test filter item - not changing" },
                    },
                },
            },
        };

        var replacementFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Label = "Default group - not changing",
                    FilterItems = new List<FilterItem>
                    {
                        new() { Id = Guid.NewGuid(), Label = "Test filter item - not changing" },
                    },
                },
            },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var originalLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };
        var observationForOriginalLocation = new Observation
        {
            SubjectId = originalReleaseSubject.SubjectId,
            Location = originalLocation,
        };

        var replacementLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            Country = _england,
            LocalAuthority = _derby,
        };
        var observationForReplacementLocation = new Observation
        {
            SubjectId = replacementReleaseSubject.SubjectId,
            Location = replacementLocation,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = [],
                Indicators = [originalIndicator.Id],
                LocationIds = [originalLocation.Id],
                TimePeriod = timePeriod,
                FilterHierarchiesOptions = new List<FilterHierarchyOptions>
                {
                    new()
                    {
                        LeafFilterId = originalFilter2.Id,
                        // This would actually be an invalid data set, as there should also be two
                        // additional Total filterItems for both filters in a filter hierarchy
                        Options =
                        [
                            [originalFilterItem1Id, originalFilterItem2Id],
                        ],
                    },
                },
            },
            Table = new TableBuilderConfiguration
            {
                TableHeaders = new TableHeaders
                {
                    ColumnGroups = new List<List<TableHeader>>
                    {
                        new()
                        {
                            TableHeader.NewLocationHeader(
                                GeographicLevel.LocalAuthority,
                                originalLocation.Id.ToString()
                            ),
                        },
                    },
                    Columns = new List<TableHeader>
                    {
                        new("2019_CY", TableHeaderType.TimePeriod),
                        new("2020_CY", TableHeaderType.TimePeriod),
                    },
                    RowGroups = new List<List<TableHeader>>
                    {
                        new()
                        {
                            new TableHeader(originalFilterItem1Id.ToString(), TableHeaderType.Filter),
                            new TableHeader(originalFilterItem2Id.ToString(), TableHeaderType.Filter),
                        },
                    },
                    Rows = new List<TableHeader> { new(originalIndicator.Id.ToString(), TableHeaderType.Indicator) },
                },
            },
            Charts = [],
            ReleaseVersion = releaseVersion,
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter1.Id,
                        CreateFilterMapping(
                            original: originalFilter1,
                            replacementFilter1,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilter1.FilterGroups[0].Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilter1.FilterGroups[0],
                                        replacement: replacementFilter1.FilterGroups[0],
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilter1.FilterGroups[0].FilterItems[0].Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilter1.FilterGroups[0].FilterItems[0].Id,
                                                    OriginalLabel = originalFilter1
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                    ReplacementId = replacementFilter1
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Id,
                                                    ReplacementLabel = replacementFilter1
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                    {
                        originalFilter2.Id,
                        CreateFilterMapping(
                            original: originalFilter2,
                            replacementFilter2,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilter2.FilterGroups[0].Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilter2.FilterGroups[0],
                                        replacement: replacementFilter2.FilterGroups[0],
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilter2.FilterGroups[0].FilterItems[0].Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilter2.FilterGroups[0].FilterItems[0].Id,
                                                    OriginalLabel = originalFilter2
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                    ReplacementId = replacementFilter2
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Id,
                                                    ReplacementLabel = replacementFilter2
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            )
            .WithLocationMappings(
                new Dictionary<Guid, LocationMapping>
                {
                    { originalLocation.Id, CreateLocationMapping(originalLocation, replacementLocation) },
                }
            );

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(
                originalFilter1,
                originalFilter2,
                replacementFilter1,
                replacementFilter2
            );
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(originalLocation, replacementLocation);
            statisticsDbContext.Observation.AddRange(observationForOriginalLocation, observationForReplacementLocation);
            await statisticsDbContext.SaveChangesAsync();
        }

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);

        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);

            result.AssertRight();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            // Check that the original file was unlinked from the replacement before the mock call to remove it.
            var originalFileUpdated = await contentDbContext.Files.FindAsync(originalFile.Id);
            Assert.NotNull(originalFileUpdated);
            Assert.Null(originalFileUpdated.ReplacedById);

            // Check that the replacement file was unlinked from the original.
            var replacementFileUpdated = await contentDbContext.Files.FindAsync(replacementFile.Id);
            Assert.NotNull(replacementFileUpdated);
            Assert.Null(replacementFileUpdated.ReplacingId);

            var replacedDataBlock = await contentDbContext.DataBlockVersions.FirstAsync(db =>
                db.Id == dataBlockVersion.Id
            );
            Assert.Equal(dataBlockVersion.Name, replacedDataBlock.Name);
            Assert.Equal(replacementReleaseSubject.SubjectId, replacedDataBlock.Query.SubjectId);

            Assert.Single(replacedDataBlock.Query.Indicators);
            Assert.Equal(replacementIndicator.Id, replacedDataBlock.Query.Indicators.First());

            var replacedLocationId = Assert.Single(replacedDataBlock.Query.LocationIds);
            Assert.Equal(replacementLocation.Id, replacedLocationId);

            Assert.NotNull(replacedDataBlock.Query.TimePeriod);
            timePeriod.AssertDeepEqualTo(replacedDataBlock.Query.TimePeriod);

            Assert.Empty(replacedDataBlock.Query.GetNonHierarchicalFilterItemIds());

            var hierarchiesOptions = replacedDataBlock.Query.FilterHierarchiesOptions;
            Assert.NotNull(hierarchiesOptions);

            var hierarchyOptions = Assert.Single(hierarchiesOptions);

            Assert.Equal(replacementFilter2.Id, hierarchyOptions.LeafFilterId);
            Assert.Equal(
                [
                    [
                        replacementFilter1.FilterGroups[0].FilterItems[0].Id,
                        replacementFilter2.FilterGroups[0].FilterItems[0].Id,
                    ],
                ],
                hierarchyOptions.Options
            );
        }
    }

    [Fact]
    public async Task Replace_MapChart_ReplacesChartDataSetConfigs()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem1 },
        };

        var originalFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem2 },
        };

        var replacementFilterGroup1 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem1 },
        };

        var replacementFilterGroup2 = new FilterGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem2 },
        };

        var originalFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup1 },
        };

        var originalFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup2 },
        };

        var replacementFilter1 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup1 },
        };

        var replacementFilter2 = new Filter
        {
            Id = Guid.NewGuid(),
            Label = "Test filter 2 - not changing",
            Name = "test_filter_2_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup2 },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var originalLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };
        var observationForOriginalLocation = new Observation
        {
            SubjectId = originalReleaseSubject.SubjectId,
            Location = originalLocation,
        };

        var replacementLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            Country = _england,
            LocalAuthority = _derby,
        };
        var observationForReplacementLocation = new Observation
        {
            SubjectId = replacementReleaseSubject.SubjectId,
            Location = replacementLocation,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = new[] { originalFilterItem1.Id, originalFilterItem2.Id },
                Indicators = new[] { originalIndicator.Id },
                LocationIds = ListOf(originalLocation.Id),
                TimePeriod = timePeriod,
            },
            Table = new TableBuilderConfiguration(),
            Charts = new List<IChart>
            {
                new MapChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>(),
                    Map = new MapChartConfig
                    {
                        DataSetConfigs = new List<ChartDataSetConfig>
                        {
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id, originalFilterItem2.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation.Id,
                                    },
                                },
                            },
                        },
                    },
                },
            },
            ReleaseVersion = releaseVersion,
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter1.Id,
                        CreateFilterMapping(
                            original: originalFilter1,
                            replacement: replacementFilter1,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup1.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup1,
                                        replacement: replacementFilterGroup1,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem1.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem1.Id,
                                                    OriginalLabel = originalFilterItem1.Label,
                                                    ReplacementId = replacementFilterItem1.Id,
                                                    ReplacementLabel = replacementFilterItem1.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                    {
                        originalFilter2.Id,
                        CreateFilterMapping(
                            original: originalFilter2,
                            replacement: replacementFilter2,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup2.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup2,
                                        replacement: replacementFilterGroup2,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem2.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem2.Id,
                                                    OriginalLabel = originalFilterItem2.Label,
                                                    ReplacementId = replacementFilterItem2.Id,
                                                    ReplacementLabel = replacementFilterItem2.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            )
            .WithLocationMappings(
                new Dictionary<Guid, LocationMapping>
                {
                    { originalLocation.Id, CreateLocationMapping(originalLocation, replacementLocation) },
                }
            );

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(
                originalFilter1,
                originalFilter2,
                replacementFilter1,
                replacementFilter2
            );
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(originalLocation, replacementLocation);
            statisticsDbContext.Observation.AddRange(observationForOriginalLocation, observationForReplacementLocation);
            await statisticsDbContext.SaveChangesAsync();
        }

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);

        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            result.AssertRight();

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            var replacedDataBlock = await contentDbContext.DataBlockVersions.FirstAsync(db =>
                db.Id == dataBlockVersion.Id
            );

            var mapChart = Assert.IsType<MapChart>(replacedDataBlock.Charts[0]);

            var chartDataSetConfigs = mapChart.Map.DataSetConfigs;
            Assert.NotNull(chartDataSetConfigs);
            var chartDataSetConfig = Assert.Single(chartDataSetConfigs);

            Assert.Equal(2, chartDataSetConfig.DataSet.Filters.Count);
            Assert.Equal(replacementFilterItem1.Id, chartDataSetConfig.DataSet.Filters[0]);
            Assert.Equal(replacementFilterItem2.Id, chartDataSetConfig.DataSet.Filters[1]);

            Assert.Equal(replacementIndicator.Id, chartDataSetConfig.DataSet.Indicator);

            Assert.NotNull(chartDataSetConfig.DataSet.Location);
            Assert.Equal(replacementLocation.Id, chartDataSetConfig.DataSet.Location!.Value);
        }
    }

    [Fact]
    public async Task Replace_MapChart_ReplacesChartDataSetConfigsWithNullLocation()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterGroup1 = new FilterGroup
        {
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem1 },
        };

        var replacementFilterGroup1 = new FilterGroup
        {
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem1 },
        };

        var originalFilter1 = new Filter
        {
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup1 },
        };

        var replacementFilter1 = new Filter
        {
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup1 },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = new[] { originalFilterItem1.Id },
                Indicators = new[] { originalIndicator.Id },
                LocationIds = new List<Guid>(),
                TimePeriod = timePeriod,
            },
            Table = new TableBuilderConfiguration(),
            Charts = new List<IChart>
            {
                new MapChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>(),
                    Map = new MapChartConfig
                    {
                        DataSetConfigs = new List<ChartDataSetConfig>
                        {
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = null,
                                },
                            },
                        },
                    },
                },
            },
            ReleaseVersion = releaseVersion,
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter1.Id,
                        CreateFilterMapping(
                            original: originalFilter1,
                            replacement: replacementFilter1,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup1.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup1,
                                        replacement: replacementFilterGroup1,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem1.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem1.Id,
                                                    OriginalLabel = originalFilterItem1.Label,
                                                    ReplacementId = replacementFilterItem1.Id,
                                                    ReplacementLabel = replacementFilterItem1.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            );

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(originalFilter1, replacementFilter1);
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            await statisticsDbContext.SaveChangesAsync();
        }

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);

        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);

            result.AssertRight();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            var replacedDataBlock = await contentDbContext.DataBlockVersions.SingleAsync(db =>
                db.Id == dataBlockVersion.Id
            );

            var mapChart = Assert.IsType<MapChart>(replacedDataBlock.Charts[0]);

            var chartDataSetConfigs = mapChart.Map.DataSetConfigs;
            Assert.NotNull(chartDataSetConfigs);
            var chartDataSetConfig = Assert.Single(chartDataSetConfigs);

            var filterId = Assert.Single(chartDataSetConfig.DataSet.Filters);
            Assert.Equal(replacementFilterItem1.Id, filterId);

            Assert.Equal(replacementIndicator.Id, chartDataSetConfig.DataSet.Indicator);

            Assert.Null(chartDataSetConfig.DataSet.Location);
        }
    }

    [Fact]
    public async Task Replace_MultipleOriginalLocationsMappedToSameReplacementLocation_DeduplicatesLocations()
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item - not changing" };

        var originalFilterGroup1 = new FilterGroup
        {
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { originalFilterItem1 },
        };

        var replacementFilterGroup1 = new FilterGroup
        {
            Label = "Default group - not changing",
            FilterItems = new List<FilterItem> { replacementFilterItem1 },
        };

        var originalFilter1 = new Filter
        {
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup1 },
        };

        var replacementFilter1 = new Filter
        {
            Label = "Test filter 1 - not changing",
            Name = "test_filter_1_not_changing",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup1 },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator - not changing",
            Name = "indicator_not_changing",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group - not changing",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var originalLocation1 = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        // Same code as _derby, but different name
        var originalLocation2 = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = new LocalAuthority("E06000015", "", "Derby City"),
        };

        var replacementLocation = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var timePeriod = new TimePeriodQuery
        {
            StartYear = 2019,
            StartCode = CalendarYear,
            EndYear = 2020,
            EndCode = CalendarYear,
        };

        var dataBlockVersion = new DataBlockVersion
        {
            Name = "Test DataBlock",
            Query = new FullTableQuery
            {
                SubjectId = originalReleaseSubject.SubjectId,
                Filters = new[] { originalFilterItem1.Id },
                Indicators = new[] { originalIndicator.Id },
                LocationIds = ListOf(originalLocation1.Id, originalLocation2.Id),
                TimePeriod = timePeriod,
            },
            Table = new TableBuilderConfiguration
            {
                TableHeaders = new TableHeaders
                {
                    ColumnGroups = new List<List<TableHeader>>
                    {
                        new() { new TableHeader(originalFilterItem1.Id.ToString(), TableHeaderType.Filter) },
                    },
                    Columns = new List<TableHeader>
                    {
                        new("2019_CY", TableHeaderType.TimePeriod),
                        new("2020_CY", TableHeaderType.TimePeriod),
                    },
                    RowGroups = new List<List<TableHeader>>
                    {
                        new() { new TableHeader(originalIndicator.Id.ToString(), TableHeaderType.Indicator) },
                    },
                    Rows = new List<TableHeader>
                    {
                        TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalLocation1.Id.ToString()),
                        TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalLocation2.Id.ToString()),
                    },
                },
            },
            Charts = new List<IChart>
            {
                new LineChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>
                    {
                        {
                            "major",
                            new ChartAxisConfiguration
                            {
                                DataSets = new List<ChartDataSet>
                                {
                                    new()
                                    {
                                        Filters = new List<Guid> { originalFilterItem1.Id },
                                        Indicator = originalIndicator.Id,
                                        Location = new ChartDataSetLocation
                                        {
                                            Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                            Value = originalLocation1.Id,
                                        },
                                    },
                                    new()
                                    {
                                        Filters = new List<Guid> { originalFilterItem1.Id },
                                        Indicator = originalIndicator.Id,
                                        Location = new ChartDataSetLocation
                                        {
                                            Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                            Value = originalLocation2.Id,
                                        },
                                    },
                                },
                            }
                        },
                    },
                    Legend = new ChartLegend
                    {
                        Items = new List<ChartLegendItem>
                        {
                            new()
                            {
                                Label = "Location 1",
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation1.Id,
                                    },
                                },
                            },
                            new()
                            {
                                Label = "Location 2",
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation2.Id,
                                    },
                                },
                            },
                        },
                    },
                },
                new MapChart
                {
                    Axes = new Dictionary<string, ChartAxisConfiguration>(),
                    Map = new MapChartConfig
                    {
                        DataSetConfigs = new List<ChartDataSetConfig>
                        {
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation1.Id,
                                    },
                                },
                            },
                            new()
                            {
                                DataSet = new ChartBaseDataSet
                                {
                                    Filters = new List<Guid> { originalFilterItem1.Id },
                                    Indicator = originalIndicator.Id,
                                    Location = new ChartDataSetLocation
                                    {
                                        Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                                        Value = originalLocation2.Id,
                                    },
                                },
                            },
                        },
                    },
                },
            },
            ReleaseVersion = releaseVersion,
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter1.Id,
                        CreateFilterMapping(
                            original: originalFilter1,
                            replacement: replacementFilter1,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup1.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup1,
                                        replacement: replacementFilterGroup1,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem1.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem1.Id,
                                                    OriginalLabel = originalFilterItem1.Label,
                                                    ReplacementId = replacementFilterItem1.Id,
                                                    ReplacementLabel = replacementFilterItem1.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            )
            .WithLocationMappings(
                new Dictionary<Guid, LocationMapping>
                {
                    { originalLocation1.Id, CreateLocationMapping(originalLocation1, replacementLocation) },
                    { originalLocation2.Id, CreateLocationMapping(originalLocation2, replacementLocation) },
                }
            );

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(originalFilter1, replacementFilter1);
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(originalLocation1, originalLocation2, replacementLocation);
            statisticsDbContext.Observation.AddRange(
                new Observation { SubjectId = originalReleaseSubject.SubjectId, Location = originalLocation1 },
                new Observation { SubjectId = originalReleaseSubject.SubjectId, Location = originalLocation2 },
                new Observation { SubjectId = replacementReleaseSubject.SubjectId, Location = replacementLocation }
            );
            await statisticsDbContext.SaveChangesAsync();
        }

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);

        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object,
                    releaseFileRepository: releaseFileRepository.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);

            result.AssertRight();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            var replacedDataBlock = await contentDbContext.DataBlockVersions.SingleAsync(db =>
                db.Id == dataBlockVersion.Id
            );

            var replacedLocationId = Assert.Single(replacedDataBlock.Query.LocationIds);
            Assert.Equal(replacementLocation.Id, replacedLocationId);

            var tableHeaders = replacedDataBlock.Table.TableHeaders;

            var rowHeader = Assert.Single(tableHeaders.Rows);
            Assert.Equal(TableHeaderType.Location, rowHeader.Type);
            Assert.Equal(replacementLocation.Id.ToString(), rowHeader.Value);

            Assert.Equal(["2019_CY", "2020_CY"], tableHeaders.Columns.Select(header => header.Value));

            var columnGroup = Assert.Single(tableHeaders.ColumnGroups);
            var columnGroupHeader = Assert.Single(columnGroup);
            Assert.Equal(replacementFilterItem1.Id.ToString(), columnGroupHeader.Value);

            var rowGroup = Assert.Single(tableHeaders.RowGroups);
            var rowGroupHeader = Assert.Single(rowGroup);
            Assert.Equal(replacementIndicator.Id.ToString(), rowGroupHeader.Value);

            var lineChart = Assert.IsType<LineChart>(replacedDataBlock.Charts[0]);

            var majorAxis = lineChart.Axes?["major"];
            Assert.NotNull(majorAxis);
            var majorAxisDataSet = Assert.Single(majorAxis.DataSets);
            Assert.NotNull(majorAxisDataSet.Location);
            Assert.Equal(replacementLocation.Id, majorAxisDataSet.Location.Value);

            Assert.NotNull(lineChart.Legend);
            var legendItem = Assert.Single(lineChart.Legend.Items);
            Assert.Equal("Location 1", legendItem.Label);
            Assert.NotNull(legendItem.DataSet.Location);
            Assert.Equal(replacementLocation.Id, legendItem.DataSet.Location.Value);

            var mapChart = Assert.IsType<MapChart>(replacedDataBlock.Charts[1]);

            var mapDataSetConfig = Assert.Single(mapChart.Map.DataSetConfigs);
            Assert.NotNull(mapDataSetConfig.DataSet.Location);
            Assert.Equal(replacementLocation.Id, mapDataSetConfig.DataSet.Location.Value);
        }
    }

    [Fact]
    public async Task Replace_SomeOriginalLocationsMappedToSameReplacementLocation_KeepsOrderAndOtherLocations()
    {
        var originalDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var originalNottingham = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _nottingham,
        };

        // Same code as _derby, but different name
        var originalDerbyCity = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = new LocalAuthority("E06000015", "", "Derby City"),
        };

        var replacementDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var replacementNottingham = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _nottingham,
        };

        var (replacedDataBlock, _) = await ReplaceDataBlockWithLocationMappings(
            [
                (originalDerby, replacementDerby),
                (originalNottingham, replacementNottingham),
                (originalDerbyCity, replacementDerby),
            ],
            originalIds => new DataBlockVersion
            {
                Name = "Test DataBlock",
                Query = new FullTableQuery
                {
                    SubjectId = originalIds.SubjectId,
                    Filters = new[] { originalIds.FilterItem1Id },
                    Indicators = new[] { originalIds.IndicatorId },
                    LocationIds = ListOf(originalDerby.Id, originalNottingham.Id, originalDerbyCity.Id),
                    TimePeriod = new TimePeriodQuery
                    {
                        StartYear = 2019,
                        StartCode = CalendarYear,
                        EndYear = 2020,
                        EndCode = CalendarYear,
                    },
                },
                Table = new TableBuilderConfiguration
                {
                    TableHeaders = new TableHeaders
                    {
                        ColumnGroups = new List<List<TableHeader>>
                        {
                            new() { new TableHeader(originalIds.FilterItem1Id.ToString(), TableHeaderType.Filter) },
                        },
                        Columns = new List<TableHeader>
                        {
                            new("2019_CY", TableHeaderType.TimePeriod),
                            new("2020_CY", TableHeaderType.TimePeriod),
                        },
                        RowGroups = new List<List<TableHeader>>
                        {
                            new() { new TableHeader(originalIds.IndicatorId.ToString(), TableHeaderType.Indicator) },
                        },
                        Rows = new List<TableHeader>
                        {
                            TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalDerby.Id.ToString()),
                            TableHeader.NewLocationHeader(
                                GeographicLevel.LocalAuthority,
                                originalNottingham.Id.ToString()
                            ),
                            TableHeader.NewLocationHeader(
                                GeographicLevel.LocalAuthority,
                                originalDerbyCity.Id.ToString()
                            ),
                        },
                    },
                },
            }
        );

        Assert.Equal([replacementDerby.Id, replacementNottingham.Id], replacedDataBlock.Query.LocationIds);

        Assert.Equal(
            [replacementDerby.Id.ToString(), replacementNottingham.Id.ToString()],
            replacedDataBlock.Table.TableHeaders.Rows.Select(header => header.Value)
        );
    }

    [Theory]
    [InlineData(nameof(TableHeaders.Columns))]
    [InlineData(nameof(TableHeaders.ColumnGroups))]
    [InlineData(nameof(TableHeaders.RowGroups))]
    public async Task Replace_MultipleOriginalLocationsMappedToSameReplacementLocation_DeduplicatesLocationHeaders(
        string locationHeadersPosition
    )
    {
        var originalDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var originalNottingham = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _nottingham,
        };

        // Same code as _derby, but different name
        var originalDerbyCity = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = new LocalAuthority("E06000015", "", "Derby City"),
        };

        var replacementDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var replacementNottingham = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _nottingham,
        };

        var (replacedDataBlock, _) = await ReplaceDataBlockWithLocationMappings(
            [
                (originalDerby, replacementDerby),
                (originalNottingham, replacementNottingham),
                (originalDerbyCity, replacementDerby),
            ],
            originalIds =>
            {
                List<TableHeader> locationHeaders =
                [
                    TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalDerby.Id.ToString()),
                    TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalNottingham.Id.ToString()),
                    TableHeader.NewLocationHeader(GeographicLevel.LocalAuthority, originalDerbyCity.Id.ToString()),
                ];

                List<TableHeader> timePeriodHeaders =
                [
                    new("2019_CY", TableHeaderType.TimePeriod),
                    new("2020_CY", TableHeaderType.TimePeriod),
                ];

                List<TableHeader> filterHeaders = [new(originalIds.FilterItem1Id.ToString(), TableHeaderType.Filter)];

                List<TableHeader> indicatorHeaders =
                [
                    new(originalIds.IndicatorId.ToString(), TableHeaderType.Indicator),
                ];

                return new DataBlockVersion
                {
                    Name = "Test DataBlock",
                    Query = new FullTableQuery
                    {
                        SubjectId = originalIds.SubjectId,
                        Filters = new[] { originalIds.FilterItem1Id },
                        Indicators = new[] { originalIds.IndicatorId },
                        LocationIds = ListOf(originalDerby.Id, originalNottingham.Id, originalDerbyCity.Id),
                        TimePeriod = new TimePeriodQuery
                        {
                            StartYear = 2019,
                            StartCode = CalendarYear,
                            EndYear = 2020,
                            EndCode = CalendarYear,
                        },
                    },
                    Table = new TableBuilderConfiguration
                    {
                        TableHeaders = locationHeadersPosition switch
                        {
                            nameof(TableHeaders.Columns) => new TableHeaders
                            {
                                ColumnGroups = [filterHeaders],
                                Columns = locationHeaders,
                                RowGroups = [indicatorHeaders],
                                Rows = timePeriodHeaders,
                            },
                            nameof(TableHeaders.ColumnGroups) => new TableHeaders
                            {
                                ColumnGroups = [locationHeaders],
                                Columns = timePeriodHeaders,
                                RowGroups = [filterHeaders],
                                Rows = indicatorHeaders,
                            },
                            nameof(TableHeaders.RowGroups) => new TableHeaders
                            {
                                ColumnGroups = [filterHeaders],
                                Columns = timePeriodHeaders,
                                RowGroups = [locationHeaders],
                                Rows = indicatorHeaders,
                            },
                            _ => throw new ArgumentOutOfRangeException(nameof(locationHeadersPosition)),
                        },
                    },
                };
            }
        );

        var tableHeaders = replacedDataBlock.Table.TableHeaders;

        var replacedLocationHeaders = locationHeadersPosition switch
        {
            nameof(TableHeaders.Columns) => tableHeaders.Columns,
            nameof(TableHeaders.ColumnGroups) => Assert.Single(tableHeaders.ColumnGroups),
            nameof(TableHeaders.RowGroups) => Assert.Single(tableHeaders.RowGroups),
            _ => throw new ArgumentOutOfRangeException(nameof(locationHeadersPosition)),
        };

        Assert.Equal(
            [replacementDerby.Id.ToString(), replacementNottingham.Id.ToString()],
            replacedLocationHeaders.Select(header => header.Value)
        );
    }

    [Fact]
    public async Task Replace_MultipleOriginalLocationsMappedToSameReplacementLocation_KeepsChartDataSetsThatDifferOtherwise()
    {
        var originalDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        // Same code as _derby, but different name
        var originalDerbyCity = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = new LocalAuthority("E06000015", "", "Derby City"),
        };

        var replacementDerby = new Location
        {
            Id = Guid.NewGuid(),
            GeographicLevel = GeographicLevel.LocalAuthority,
            LocalAuthority = _derby,
        };

        var (replacedDataBlock, replacementIds) = await ReplaceDataBlockWithLocationMappings(
            [(originalDerby, replacementDerby), (originalDerbyCity, replacementDerby)],
            originalIds =>
            {
                ChartDataSet CreateDataSet(Location location, string timePeriod, params Guid[] filterItemIds)
                {
                    return new ChartDataSet
                    {
                        Filters = filterItemIds.ToList(),
                        Indicator = originalIds.IndicatorId,
                        Location = new ChartDataSetLocation
                        {
                            Level = GeographicLevel.LocalAuthority.ToString().CamelCase(),
                            Value = location.Id,
                        },
                        TimePeriod = timePeriod,
                    };
                }

                return new DataBlockVersion
                {
                    Name = "Test DataBlock",
                    Query = new FullTableQuery
                    {
                        SubjectId = originalIds.SubjectId,
                        Filters = new[] { originalIds.FilterItem1Id, originalIds.FilterItem2Id },
                        Indicators = new[] { originalIds.IndicatorId },
                        LocationIds = ListOf(originalDerby.Id, originalDerbyCity.Id),
                        TimePeriod = new TimePeriodQuery
                        {
                            StartYear = 2019,
                            StartCode = CalendarYear,
                            EndYear = 2020,
                            EndCode = CalendarYear,
                        },
                    },
                    Table = new TableBuilderConfiguration { TableHeaders = new TableHeaders() },
                    Charts = new List<IChart>
                    {
                        new LineChart
                        {
                            Axes = new Dictionary<string, ChartAxisConfiguration>
                            {
                                {
                                    "major",
                                    new ChartAxisConfiguration
                                    {
                                        DataSets = new List<ChartDataSet>
                                        {
                                            CreateDataSet(originalDerby, "2019_CY", originalIds.FilterItem1Id),
                                            // Same as the first once the locations are replaced
                                            CreateDataSet(originalDerbyCity, "2019_CY", originalIds.FilterItem1Id),
                                            // Different time period
                                            CreateDataSet(originalDerbyCity, "2020_CY", originalIds.FilterItem1Id),
                                            // Different filter item
                                            CreateDataSet(originalDerbyCity, "2019_CY", originalIds.FilterItem2Id),
                                            CreateDataSet(
                                                originalDerby,
                                                "2019_CY",
                                                originalIds.FilterItem1Id,
                                                originalIds.FilterItem2Id
                                            ),
                                            // Same filter items as the previous one, in a different order
                                            CreateDataSet(
                                                originalDerbyCity,
                                                "2019_CY",
                                                originalIds.FilterItem2Id,
                                                originalIds.FilterItem1Id
                                            ),
                                        },
                                    }
                                },
                            },
                        },
                    },
                };
            }
        );

        var lineChart = Assert.IsType<LineChart>(Assert.Single(replacedDataBlock.Charts));
        var majorAxis = lineChart.Axes?["major"];
        Assert.NotNull(majorAxis);

        Assert.All(
            majorAxis.DataSets,
            dataSet =>
            {
                Assert.Equal(replacementIds.IndicatorId, dataSet.Indicator);
                Assert.NotNull(dataSet.Location);
                Assert.Equal(replacementDerby.Id, dataSet.Location.Value);
            }
        );

        Assert.Equal(
            [
                $"{replacementIds.FilterItem1Id} 2019_CY",
                $"{replacementIds.FilterItem1Id} 2020_CY",
                $"{replacementIds.FilterItem2Id} 2019_CY",
                $"{replacementIds.FilterItem1Id},{replacementIds.FilterItem2Id} 2019_CY",
            ],
            majorAxis.DataSets.Select(dataSet => $"{string.Join(",", dataSet.Filters)} {dataSet.TimePeriod}")
        );
    }

    [Fact]
    public async Task Replace_FilterSequenceIsReplaced()
    {
        // Basic test replacing a filter sequence, exercising the service with in-memory data and dependencies.
        // See ReplaceServiceHelperTests.ReplaceFilterSequence for a more comprehensive test of the actual replacement.

        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        // Define a set of filters, filter groups and filter items belonging to the original subject
        var originalFilters = new List<Filter>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Label = "Filter a",
                Name = "filter_a",
                Subject = originalReleaseSubject.Subject,
                FilterGroups = new List<FilterGroup>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Label = "Group a",
                        FilterItems = new List<FilterItem>
                        {
                            new() { Id = Guid.NewGuid(), Label = "Item a" },
                            new() { Id = Guid.NewGuid(), Label = "Item b" },
                        },
                    },
                },
            },
        };

        // Define a sequence for the original subject which is expected to be updated after the replacement
        originalReleaseFile.FilterSequence = new List<FilterSequenceEntry>
        {
            // Filter a
            new(
                originalFilters[0].Id,
                new List<FilterGroupSequenceEntry>
                {
                    // Group a
                    new(
                        originalFilters[0].FilterGroups[0].Id,
                        new List<Guid>
                        {
                            // Item b, Indicator a
                            originalFilters[0].FilterGroups[0].FilterItems[1].Id,
                            originalFilters[0].FilterGroups[0].FilterItems[0].Id,
                        }
                    ),
                }
            ),
        };

        // Define the set of filters, filter groups and filter items belonging to the replacement subject
        var replacementFilters = new List<Filter>
        {
            // 'Filter a' is identical
            new()
            {
                Id = Guid.NewGuid(),
                Label = "Filter a",
                Name = "filter_a",
                Subject = replacementReleaseSubject.Subject,
                FilterGroups = new List<FilterGroup>
                {
                    // 'Group a' is identical
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Label = "Group a",
                        FilterItems = new List<FilterItem>
                        {
                            new() { Id = Guid.NewGuid(), Label = "Item a" },
                            new() { Id = Guid.NewGuid(), Label = "Item b" },
                        },
                    },
                },
            },
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilters[0].Id,
                        CreateFilterMapping(
                            original: originalFilters[0],
                            replacement: replacementFilters[0],
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilters[0].FilterGroups[0].Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilters[0].FilterGroups[0],
                                        replacement: replacementFilters[0].FilterGroups[0],
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilters[0].FilterGroups[0].FilterItems[0].Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilters[0].FilterGroups[0].FilterItems[0].Id,
                                                    OriginalLabel = originalFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                    ReplacementId = replacementFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Id,
                                                    ReplacementLabel = replacementFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[0]
                                                        .Label,
                                                }
                                            },
                                            {
                                                originalFilters[0].FilterGroups[0].FilterItems[1].Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilters[0].FilterGroups[0].FilterItems[1].Id,
                                                    OriginalLabel = originalFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[1]
                                                        .Label,
                                                    ReplacementId = replacementFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[1]
                                                        .Id,
                                                    ReplacementLabel = replacementFilters[0]
                                                        .FilterGroups[0]
                                                        .FilterItems[1]
                                                        .Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(originalFilters);
            statisticsDbContext.Filter.AddRange(replacementFilters);
            await statisticsDbContext.SaveChangesAsync();
        }

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(new List<(int Year, TimeIdentifier TimeIdentifier)>());

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            result.AssertRight();

            VerifyAllMocks(releaseVersionService, timePeriodService);
        }

        await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
        {
            var replacedReleaseFile = await contentDbContext.ReleaseFiles.SingleAsync(rf =>
                rf.ReleaseVersionId == statsReleaseVersion.Id
                && rf.File.SubjectId == replacementReleaseSubject.SubjectId
            );

            // Verify the updated sequence of filters on the replacement subject
            var updatedSequence = replacedReleaseFile.FilterSequence;
            Assert.NotNull(updatedSequence);

            // 'Filter a' should be the only filter in the sequence
            var filterA = Assert.Single(updatedSequence);
            Assert.Equal(replacementFilters[0].Id, filterA.Id);
            var filterAGroups = filterA.FilterGroupSequence;

            // 'Group a' should be the only group in the sequence
            var filterAGroupA = Assert.Single(filterAGroups);
            Assert.Equal(replacementFilters[0].FilterGroups[0].Id, filterAGroupA.Id);

            // 'Group a' should still have two filter items in the same order as the original sequence
            Assert.Equal(2, filterAGroupA.FilterItemSequence.Count);
            Assert.Equal(replacementFilters[0].FilterGroups[0].FilterItems[1].Id, filterAGroupA.FilterItemSequence[0]);
            Assert.Equal(replacementFilters[0].FilterGroups[0].FilterItems[0].Id, filterAGroupA.FilterItemSequence[1]);
        }
    }

    [Fact]
    public async Task Replace_IndicatorSequenceIsReplaced()
    {
        // Basic test replacing an indicator sequence, exercising the service with in-memory data and dependencies.
        // See ReplaceServiceHelperTests.ReplaceIndicatorSequence for a more comprehensive test of the actual replacement.

        var contentReleaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(contentReleaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = contentReleaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = contentReleaseVersion, File = replacementFile };

        var originalIndicatorA = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator a",
            Name = "indicator_a",
        };
        var originalIndicatorB = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator b",
            Name = "indicator_b",
        };

        // Define a set of indicator groups and indicators belonging to the original subject
        var originalGroups = new List<IndicatorGroup>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Label = "Group a",
                Subject = originalReleaseSubject.Subject,
                Indicators = new List<Indicator> { originalIndicatorA, originalIndicatorB },
            },
        };

        // Define a sequence for the original subject which is expected to be updated after the replacement
        originalReleaseFile.IndicatorSequence = new List<IndicatorGroupSequenceEntry>
        {
            // Group a
            new(
                originalGroups[0].Id,
                new List<Guid>
                {
                    // Indicator b, Indicator a
                    originalGroups[0].Indicators[1].Id,
                    originalGroups[0].Indicators[0].Id,
                }
            ),
        };

        // Pair the original indicators, which is expected to be carried forward to the replacement indicators
        originalReleaseFile.PairedIndicators =
        [
            new PairedIndicatorEntry(ParentIndicatorId: originalIndicatorA.Id, ChildIndicatorId: originalIndicatorB.Id),
        ];

        var replacementIndicatorA = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator a",
            Name = "indicator_a",
        };
        var replacementIndicatorB = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Indicator b",
            Name = "indicator_b",
        };

        // Define the set of indicator groups and indicators belonging to the replacement subject
        var replacementGroups = new List<IndicatorGroup>
        {
            // 'Group a' is identical
            new()
            {
                Id = Guid.NewGuid(),
                Label = "Group a",
                Subject = replacementReleaseSubject.Subject,
                Indicators = new List<Indicator> { replacementIndicatorA, replacementIndicatorB },
            },
        };

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicatorA.Id,
                        CreateIndicatorMapping(
                            originalIndicatorA,
                            originalGroups[0],
                            replacementIndicatorA,
                            replacementGroups[0]
                        )
                    },
                    {
                        originalIndicatorB.Id,
                        CreateIndicatorMapping(
                            originalIndicatorB,
                            originalGroups[0],
                            replacementIndicatorB,
                            replacementGroups[0]
                        )
                    },
                }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();
        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(contentReleaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.IndicatorGroup.AddRange(originalGroups);
            statisticsDbContext.IndicatorGroup.AddRange(replacementGroups);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(new List<(int Year, TimeIdentifier TimeIdentifier)>());

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock =>
                mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(contentReleaseVersion.Id, originalFile.Id)
            )
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(contentReleaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: contentReleaseVersion.Id,
                originalFileId: originalFile.Id
            );

            result.AssertRight();

            VerifyAllMocks(releaseVersionService, timePeriodService);
        }

        await using (var contentDbContext = InMemoryContentDbContext(contentDbContextId))
        {
            var replacedReleaseFile = await contentDbContext.ReleaseFiles.SingleAsync(rf =>
                rf.ReleaseVersionId == statsReleaseVersion.Id
                && rf.File.SubjectId == replacementReleaseSubject.SubjectId
            );

            // Verify the updated sequence of indicators on the replacement subject
            var updatedSequence = replacedReleaseFile.IndicatorSequence;
            Assert.NotNull(updatedSequence);

            // 'Group a' should be the only group in the sequence
            var groupA = Assert.Single(updatedSequence);
            Assert.Equal(replacementGroups[0].Id, groupA.Id);

            // 'Group a' should still have two indicators in the same order as the original sequence
            Assert.Equal(2, groupA.ChildSequence.Count);
            Assert.Equal(replacementGroups[0].Indicators[1].Id, groupA.ChildSequence[0]);
            Assert.Equal(replacementGroups[0].Indicators[0].Id, groupA.ChildSequence[1]);

            // Verify the paired indicators have been mapped to the replacement indicators
            var pairedIndicator = Assert.Single(replacedReleaseFile.PairedIndicators!);
            Assert.Equal(replacementIndicatorA.Id, pairedIndicator.ParentIndicatorId);
            Assert.Equal(replacementIndicatorB.Id, pairedIndicator.ChildIndicatorId);
        }
    }

    private record DataSetIds(Guid SubjectId, Guid FilterItem1Id, Guid FilterItem2Id, Guid IndicatorId);

    private async Task<(
        DataBlockVersion ReplacedDataBlock,
        DataSetIds ReplacementIds
    )> ReplaceDataBlockWithLocationMappings(
        List<(Location Original, Location Replacement)> locationMappings,
        Func<DataSetIds, DataBlockVersion> createDataBlockVersion
    )
    {
        var releaseVersion = _fixture.DefaultReleaseVersion().Generate();

        var statsReleaseVersion = _fixture.DefaultStatsReleaseVersion().WithId(releaseVersion.Id).Generate();

        var (originalReleaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(statsReleaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateTuple2();

        var originalFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = originalReleaseSubject.SubjectId,
        };

        var replacementFile = new File
        {
            Id = Guid.NewGuid(),
            Type = FileType.Data,
            SubjectId = replacementReleaseSubject.SubjectId,
            Replacing = originalFile,
        };

        originalFile.ReplacedBy = replacementFile;

        var originalReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = originalFile };

        var replacementReleaseFile = new ReleaseFile { ReleaseVersion = releaseVersion, File = replacementFile };

        var originalFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item 1" };
        var originalFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item 2" };

        var replacementFilterItem1 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item 1" };
        var replacementFilterItem2 = new FilterItem { Id = Guid.NewGuid(), Label = "Test filter item 2" };

        var originalFilterGroup = new FilterGroup
        {
            Label = "Default group",
            FilterItems = new List<FilterItem> { originalFilterItem1, originalFilterItem2 },
        };

        var replacementFilterGroup = new FilterGroup
        {
            Label = "Default group",
            FilterItems = new List<FilterItem> { replacementFilterItem1, replacementFilterItem2 },
        };

        var originalFilter = new Filter
        {
            Label = "Test filter",
            Name = "test_filter",
            Subject = originalReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { originalFilterGroup },
        };

        var replacementFilter = new Filter
        {
            Label = "Test filter",
            Name = "test_filter",
            Subject = replacementReleaseSubject.Subject,
            FilterGroups = new List<FilterGroup> { replacementFilterGroup },
        };

        var originalIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Test indicator",
            Name = "test_indicator",
        };

        var replacementIndicator = new Indicator
        {
            Id = Guid.NewGuid(),
            Label = "Test indicator",
            Name = "test_indicator",
        };

        var originalIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group",
            Subject = originalReleaseSubject.Subject,
            Indicators = new List<Indicator> { originalIndicator },
        };

        var replacementIndicatorGroup = new IndicatorGroup
        {
            Id = Guid.NewGuid(),
            Label = "Default group",
            Subject = replacementReleaseSubject.Subject,
            Indicators = new List<Indicator> { replacementIndicator },
        };

        var dataBlockVersion = createDataBlockVersion(
            new DataSetIds(
                SubjectId: originalReleaseSubject.SubjectId,
                FilterItem1Id: originalFilterItem1.Id,
                FilterItem2Id: originalFilterItem2.Id,
                IndicatorId: originalIndicator.Id
            )
        );
        dataBlockVersion.ReleaseVersion = releaseVersion;

        var replacementDataImport = new DataImport { File = replacementFile, Status = DataImportStatus.COMPLETE };

        var dataSetMapping = _fixture
            .DefaultDataSetMapping()
            .WithOriginalDataFile(originalFile)
            .WithReplacementDataFile(replacementFile)
            .WithFilterMappings(
                new Dictionary<Guid, FilterMapping>
                {
                    {
                        originalFilter.Id,
                        CreateFilterMapping(
                            original: originalFilter,
                            replacement: replacementFilter,
                            filterGroupMappings: new Dictionary<Guid, FilterGroupMapping>
                            {
                                {
                                    originalFilterGroup.Id,
                                    CreateFilterGroupMapping(
                                        original: originalFilterGroup,
                                        replacement: replacementFilterGroup,
                                        filterItemMappings: new Dictionary<Guid, FilterItemMapping>
                                        {
                                            {
                                                originalFilterItem1.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem1.Id,
                                                    OriginalLabel = originalFilterItem1.Label,
                                                    ReplacementId = replacementFilterItem1.Id,
                                                    ReplacementLabel = replacementFilterItem1.Label,
                                                }
                                            },
                                            {
                                                originalFilterItem2.Id,
                                                new FilterItemMapping
                                                {
                                                    OriginalId = originalFilterItem2.Id,
                                                    OriginalLabel = originalFilterItem2.Label,
                                                    ReplacementId = replacementFilterItem2.Id,
                                                    ReplacementLabel = replacementFilterItem2.Label,
                                                }
                                            },
                                        }
                                    )
                                },
                            }
                        )
                    },
                }
            )
            .WithIndicatorMappings(
                new Dictionary<Guid, IndicatorMapping>
                {
                    {
                        originalIndicator.Id,
                        CreateIndicatorMapping(
                            originalIndicator,
                            originalIndicatorGroup,
                            replacementIndicator,
                            replacementIndicatorGroup
                        )
                    },
                }
            )
            .WithLocationMappings(
                locationMappings.ToDictionary(
                    mapping => mapping.Original.Id,
                    mapping => CreateLocationMapping(mapping.Original, mapping.Replacement)
                )
            );

        var originalLocations = locationMappings.Select(mapping => mapping.Original).ToList();
        var replacementLocations = locationMappings.Select(mapping => mapping.Replacement).Distinct().ToList();

        var timePeriodService = new Mock<ITimePeriodService>(Strict);
        timePeriodService
            .Setup(service => service.GetTimePeriods(replacementReleaseSubject.SubjectId))
            .ReturnsAsync(
                new List<(int Year, TimeIdentifier TimeIdentifier)> { (2019, CalendarYear), (2020, CalendarYear) }
            );

        var contentDbContextId = Guid.NewGuid().ToString();
        var statisticsDbContextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            contentDbContext.ReleaseVersions.AddRange(releaseVersion);
            contentDbContext.Files.AddRange(originalFile, replacementFile);
            contentDbContext.ReleaseFiles.AddRange(originalReleaseFile, replacementReleaseFile);
            contentDbContext.DataBlockVersions.AddRange(dataBlockVersion);
            contentDbContext.DataImports.Add(replacementDataImport);
            contentDbContext.DataSetMappings.Add(dataSetMapping);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(statsReleaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(originalReleaseSubject, replacementReleaseSubject);
            statisticsDbContext.Filter.AddRange(originalFilter, replacementFilter);
            statisticsDbContext.IndicatorGroup.AddRange(originalIndicatorGroup, replacementIndicatorGroup);
            statisticsDbContext.Location.AddRange(originalLocations.Concat(replacementLocations));
            statisticsDbContext.Observation.AddRange(
                originalLocations.Select(location => new Observation
                {
                    SubjectId = originalReleaseSubject.SubjectId,
                    Location = location,
                })
            );
            statisticsDbContext.Observation.AddRange(
                replacementLocations.Select(location => new Observation
                {
                    SubjectId = replacementReleaseSubject.SubjectId,
                    Location = location,
                })
            );
            await statisticsDbContext.SaveChangesAsync();
        }

        var dataBlockVersionCacheKey = new DataBlockVersionTableResultCacheKey(dataBlockVersion);

        var cacheKeyService = new Mock<ICacheKeyService>(Strict);
        cacheKeyService
            .Setup(service =>
                service.CreateCacheKeyForDataBlock(dataBlockVersion.ReleaseVersionId, dataBlockVersion.Id)
            )
            .ReturnsAsync(dataBlockVersionCacheKey);

        var privateBlobCacheService = new Mock<IPrivateBlobCacheService>(Strict);
        privateBlobCacheService
            .Setup(service => service.DeleteItemAsync(dataBlockVersionCacheKey))
            .Returns(Task.CompletedTask);

        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);
        releaseVersionService
            .Setup(service => service.RemoveDataFiles(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync(Unit.Instance);

        var releaseFileRepository = new Mock<IReleaseFileRepository>(Strict);
        releaseFileRepository
            .Setup(mock => mock.CheckLinkedOriginalAndReplacementReleaseFilesExist(releaseVersion.Id, originalFile.Id))
            .ReturnsAsync((originalReleaseFile, replacementReleaseFile));

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(statisticsDbContextId))
        {
            var replacementService = BuildReplacementService(
                contentDbContext,
                statisticsDbContext,
                privateBlobCacheService: privateBlobCacheService.Object,
                cacheKeyService: cacheKeyService.Object,
                releaseVersionService: releaseVersionService.Object,
                releaseFileRepository: releaseFileRepository.Object,
                replacementPlanService: BuildReplacementPlanService(
                    contentDbContext,
                    statisticsDbContext,
                    timePeriodService: timePeriodService.Object,
                    releaseFileRepository: releaseFileRepository.Object
                )
            );

            var result = await replacementService.Replace(
                releaseVersionId: releaseVersion.Id,
                originalFileId: originalFile.Id
            );

            VerifyAllMocks(privateBlobCacheService, cacheKeyService, releaseVersionService, timePeriodService);

            result.AssertRight();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contentDbContextId))
        {
            var replacedDataBlock = await contentDbContext.DataBlockVersions.SingleAsync(db =>
                db.Id == dataBlockVersion.Id
            );

            return (
                replacedDataBlock,
                new DataSetIds(
                    SubjectId: replacementReleaseSubject.SubjectId,
                    FilterItem1Id: replacementFilterItem1.Id,
                    FilterItem2Id: replacementFilterItem2.Id,
                    IndicatorId: replacementIndicator.Id
                )
            );
        }
    }

    private static Footnote CreateFootnote(
        ReleaseVersion releaseVersion,
        string content,
        List<FilterFootnote>? filterFootnotes = null,
        List<FilterGroupFootnote>? filterGroupFootnotes = null,
        List<FilterItemFootnote>? filterItemFootnotes = null,
        List<IndicatorFootnote>? indicatorFootnotes = null,
        Subject? subject = null
    )
    {
        return new Footnote
        {
            Content = content,
            Filters = filterFootnotes ?? new List<FilterFootnote>(),
            FilterGroups = filterGroupFootnotes ?? new List<FilterGroupFootnote>(),
            FilterItems = filterItemFootnotes ?? new List<FilterItemFootnote>(),
            Indicators = indicatorFootnotes ?? new List<IndicatorFootnote>(),
            Subjects =
                subject != null
                    ? new List<SubjectFootnote> { new() { Subject = subject } }
                    : new List<SubjectFootnote>(),
            ReleaseVersion = releaseVersion,
        };
    }

    private static async Task<Footnote> GetFootnoteById(StatisticsDbContext context, Guid id)
    {
        return await context
            .Footnote.Include(footnote => footnote.Filters)
            .Include(footnote => footnote.FilterGroups)
            .Include(footnote => footnote.FilterItems)
            .Include(footnote => footnote.Indicators)
            .Include(footnote => footnote.Subjects)
                .ThenInclude(subjectFootnote => subjectFootnote.Subject)
            .SingleAsync(footnote => footnote.Id == id);
    }

    private static ReplacementPlanService BuildReplacementPlanService(
        ContentDbContext contentDbContext,
        StatisticsDbContext statisticsDbContext,
        IDataSetVersionService? dataSetVersionService = null,
        ITimePeriodService? timePeriodService = null,
        IDataSetVersionMappingService? apiDataSetVersionMappingService = null,
        IReleaseFileRepository? releaseFileRepository = null
    )
    {
        var userService = AlwaysTrueUserService().Object;
        return new ReplacementPlanService(
            contentDbContext,
            statisticsDbContext,
            new FootnoteRepository(statisticsDbContext),
            new LocationRepository(statisticsDbContext),
            dataSetVersionService ?? Mock.Of<IDataSetVersionService>(Strict),
            timePeriodService ?? Mock.Of<ITimePeriodService>(Strict),
            userService,
            apiDataSetVersionMappingService ?? Mock.Of<IDataSetVersionMappingService>(Strict),
            releaseFileRepository ?? Mock.Of<IReleaseFileRepository>(Strict)
        );
    }

    private static ReplacementService BuildReplacementService(
        ContentDbContext contentDbContext,
        StatisticsDbContext statisticsDbContext,
        IReleaseVersionService? releaseVersionService = null,
        IReleaseFileRepository? releaseFileRepository = null,
        IReplacementPlanService? replacementPlanService = null,
        ICacheKeyService? cacheKeyService = null,
        IPrivateBlobCacheService? privateBlobCacheService = null
    )
    {
        return new ReplacementService(
            contentDbContext,
            statisticsDbContext,
            releaseVersionService ?? Mock.Of<IReleaseVersionService>(Strict),
            releaseFileRepository ?? Mock.Of<IReleaseFileRepository>(Strict),
            replacementPlanService ?? Mock.Of<IReplacementPlanService>(Strict),
            cacheKeyService ?? Mock.Of<ICacheKeyService>(Strict),
            privateBlobCacheService ?? Mock.Of<IPrivateBlobCacheService>(Strict)
        );
    }

    private static FilterMapping CreateFilterMapping(
        Filter original,
        Filter? replacement = null,
        Dictionary<Guid, FilterGroupMapping>? filterGroupMappings = null,
        MapStatus status = MapStatus.Unset
    )
    {
        return new FilterMapping
        {
            OriginalId = original.Id,
            OriginalColumnName = original.Name,
            OriginalLabel = original.Label,
            ReplacementId = replacement?.Id,
            ReplacementColumnName = replacement?.Name,
            ReplacementLabel = replacement?.Label,
            FilterGroupMappings = filterGroupMappings ?? [],
            Status = status,
        };
    }

    private static FilterGroupMapping CreateFilterGroupMapping(
        FilterGroup original,
        FilterGroup? replacement = null,
        Dictionary<Guid, FilterItemMapping>? filterItemMappings = null,
        MapStatus status = MapStatus.Unset
    )
    {
        return new FilterGroupMapping
        {
            OriginalId = original.Id,
            OriginalLabel = original.Label,
            ReplacementId = replacement?.Id,
            ReplacementLabel = replacement?.Label,
            FilterItemMappings = filterItemMappings ?? [],
            Status = status,
        };
    }

    private static IndicatorMapping CreateIndicatorMapping(
        Indicator original,
        IndicatorGroup originalGroup,
        Indicator? replacement = null,
        IndicatorGroup? replacementGroup = null
    )
    {
        return new IndicatorMapping
        {
            OriginalId = original.Id,
            OriginalColumnName = original.Name,
            OriginalLabel = original.Label,
            OriginalGroupId = originalGroup.Id,
            OriginalGroupLabel = originalGroup.Label,
            ReplacementId = replacement?.Id,
            ReplacementColumnName = replacement?.Name,
            ReplacementLabel = replacement?.Label,
            ReplacementGroupId = replacementGroup?.Id,
            ReplacementGroupLabel = replacementGroup?.Label,
        };
    }

    private static LocationMapping CreateLocationMapping(Location original, Location? replacement = null)
    {
        return new LocationMapping
        {
            OriginalId = original.Id,
            OriginalCode = original.ToLocationAttribute().Code!,
            OriginalName = original.ToLocationAttribute().Name!,
            OriginalGeographicLevel = original.GeographicLevel,
            ReplacementId = replacement?.Id,
            ReplacementCode = replacement?.ToLocationAttribute().Code!,
            ReplacementName = replacement?.ToLocationAttribute().Name!,
            ReplacementGeographicLevel = replacement?.GeographicLevel,
        };
    }
}
