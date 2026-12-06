using System.IO.Compression;
using Dapper;
using GovUk.Education.ExploreEducationStatistics.Common.DuckDb;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.IntegrationTests;
using GovUk.Education.ExploreEducationStatistics.Common.IntegrationTests.FunctionApp;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Parquet;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Parquet.Tables;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Processor.Functions;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Processor.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Processor.Tests.Fixture;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Processor.Tests.TestData;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Utils;
using InterpolatedSql.Dapper;
using Microsoft.EntityFrameworkCore;

#pragma warning disable CS9107 // Parameter is captured into the state of the enclosing type and its value is also passed to the base constructor. The value might be captured by the base class as well.

namespace GovUk.Education.ExploreEducationStatistics.Public.Data.Processor.Tests.Functions;

// ReSharper disable once ClassNeverInstantiated.Global
public class ImportDataFunctionTestsFixture()
    : OptimisedPublicDataProcessorCollectionFixture(
        capabilities: [PublicDataProcessorIntegrationTestCapability.Postgres]
    )
{
    public ImportMetadataFunction ImportMetadataFunction = null!;
    public ImportDataFunction ImportDataFunction = null!;

    protected override async Task AfterFactoryConstructed(OptimisedServiceCollectionLookups lookups)
    {
        await base.AfterFactoryConstructed(lookups);

        ImportMetadataFunction = lookups.GetService<ImportMetadataFunction>();
        ImportDataFunction = lookups.GetService<ImportDataFunction>();
    }

    public override async Task BeforeEachTest()
    {
        await base.BeforeEachTest();

        // The expected test data in a great deal of these tests is dependent on id sequences
        // beginning at 1, so for simplicity we reset data between each test.
        await GetPublicDataDbContext().ClearTestData();
    }
}

[CollectionDefinition(nameof(ImportDataFunctionTestsFixture))]
public class ImportDataFunctionTestsCollection : ICollectionFixture<ImportDataFunctionTestsFixture>;

[Collection(nameof(ImportDataFunctionTestsFixture))]
public abstract class ImportDataFunctionTests(ImportDataFunctionTestsFixture fixture)
    : OptimisedFunctionAppIntegrationTestBase(fixture)
{
    private const DataSetVersionImportStage Stage = DataSetVersionImportStage.ImportingData;

    public static readonly TheoryData<ProcessorTestData> DataSets =
    [
        ProcessorTestData.AbsenceSchool,
        ProcessorTestData.LargeDataSet,
    ];

    public class ImportDataTests(ImportDataFunctionTestsFixture fixture) : ImportDataFunctionTests(fixture)
    {
        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task Success(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            var savedImport = await fixture
                .GetPublicDataDbContext()
                .DataSetVersionImports.Include(dataSetVersionImport => dataSetVersionImport.DataSetVersion)
                .SingleAsync(i => i.InstanceId == instanceId);

            Assert.Equal(Stage, savedImport.Stage);
            Assert.Equal(DataSetVersionStatus.Processing, savedImport.DataSetVersion.Status);

            CommonTestDataUtils.AssertDataSetVersionDirectoryContainsOnlyFiles(
                fixture.GetDataSetVersionPathResolver(),
                dataSetVersion,
                [DataSetFilenames.CsvDataFile, DataSetFilenames.CsvMetadataFile, DataSetFilenames.DuckDbDatabaseFile]
            );
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectRowCount(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var actualRowCount = await duckDbConnection
                .SqlBuilder(
                    $"""
                    SELECT COUNT(*)
                    FROM '{DataTable.TableName:raw}'
                    """
                )
                .QuerySingleAsync<int>();

            Assert.Equal(testData.ExpectedTotalResults, actualRowCount);
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectColumns(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var actualColumns = (
                await duckDbConnection
                    .SqlBuilder($"DESCRIBE SELECT * FROM '{DataTable.TableName:raw}' LIMIT 1")
                    .QueryAsync<ParquetColumn>()
            )
                .Select(col => col.ColumnName)
                .ToList();

            string[] expectedColumns =
            [
                DataTable.Cols.Id,
                DataTable.Cols.GeographicLevel,
                DataTable.Cols.TimePeriodId,
                .. testData.ExpectedGeographicLevels.Select(DataTable.Cols.LocationId),
                .. testData.ExpectedFilters.Select(fm => DataTable.Cols.Filter(fm).Trim('"')),
                .. testData.ExpectedIndicators.Select(im => DataTable.Cols.Indicator(im).Trim('"')),
            ];

            Assert.Equal(expectedColumns.Order(), actualColumns.Order());
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectDistinctGeographicLevels(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var geographicLevelsCommand = duckDbConnection.SqlBuilder(
                $"""
                SELECT DISTINCT {DataTable.Ref().GeographicLevel:raw}
                FROM '{DataTable.TableName:raw}'
                ORDER BY {DataTable.Ref().GeographicLevel:raw}
                """
            );

            var actualGeographicLevels = (await geographicLevelsCommand.QueryAsync<string>())
                .Select(EnumUtil.GetFromEnumLabel<GeographicLevel>)
                .AsList();

            Assert.Equal(testData.ExpectedGeographicLevels.Order(), actualGeographicLevels.Order());
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectDistinctLocationOptions(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            await Assert.AllAsync(
                testData.ExpectedLocations,
                async expectedLocation =>
                {
                    var optionsCommand = duckDbConnection.SqlBuilder(
                        $"""
                        SELECT DISTINCT {LocationOptionsTable.TableName:raw}.*
                        FROM '{DataTable.TableName:raw}' JOIN '{LocationOptionsTable.TableName:raw}'
                        ON {DataTable.Ref().LocationId(
                            expectedLocation.Level
                        ):raw} = {LocationOptionsTable.Ref().Id:raw}
                        ORDER BY {LocationOptionsTable.Ref().Label:raw}
                        """
                    );

                    var actualOptions = (await optionsCommand.QueryAsync<ParquetLocationOption>()).AsList();

                    Assert.Equal(expectedLocation.Options.Count, actualOptions.Count);
                    Assert.All(
                        expectedLocation.Options.OrderBy(o => o.Label),
                        (expectedOption, index) => expectedOption.AssertEqual(actualOptions[index])
                    );
                }
            );
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectDistinctFilterOptions(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            await Assert.AllAsync(
                testData.ExpectedFilters,
                async expectedFilter =>
                {
                    var optionsCommand = duckDbConnection.SqlBuilder(
                        $"""
                        SELECT DISTINCT {FilterOptionsTable.TableName:raw}.*
                        FROM '{DataTable.TableName:raw}' JOIN '{FilterOptionsTable.TableName:raw}'
                        ON {DataTable.Ref().Col(expectedFilter.Column):raw} = {FilterOptionsTable.Ref().Id:raw}
                        ORDER BY {FilterOptionsTable.Ref().Label:raw}
                        """
                    );

                    var actualOptions = (await optionsCommand.QueryAsync<ParquetFilterOption>()).AsList();

                    Assert.Equal(expectedFilter.Options.Count, actualOptions.Count);
                    Assert.All(
                        expectedFilter.Options,
                        (expectedOption, index) =>
                        {
                            var actualOption = actualOptions[index];
                            Assert.Equal(expectedOption.Label, actualOption.Label);
                            Assert.Equal(expectedFilter.PublicId, actualOption.FilterId);
                        }
                    );
                }
            );
        }

        [Theory]
        [MemberData(nameof(DataSets))]
        public async Task DuckDbDataTable_CorrectDistinctTimePeriods(ProcessorTestData testData)
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            await ImportData(testData, dataSetVersion, instanceId);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var timePeriodsCommand = duckDbConnection.SqlBuilder(
                $"""
                SELECT DISTINCT {TimePeriodsTable.TableName:raw}.*
                FROM '{DataTable.TableName:raw}' JOIN '{TimePeriodsTable.TableName:raw}'
                ON {DataTable.Ref().TimePeriodId:raw} = {TimePeriodsTable.Ref().Id:raw}
                ORDER BY {TimePeriodsTable.Ref().Period:raw}
                """
            );

            var actualTimePeriods = (await timePeriodsCommand.QueryAsync<ParquetTimePeriod>()).AsList();

            Assert.Equal(testData.ExpectedTimePeriods.Count, actualTimePeriods.Count);
            Assert.All(
                testData.ExpectedTimePeriods,
                (expectedTimePeriod, index) =>
                {
                    var actualTimePeriod = actualTimePeriods[index];
                    Assert.Equal(
                        expectedTimePeriod.Code,
                        EnumUtil.GetFromEnumLabel<TimeIdentifier>(actualTimePeriod.Identifier)
                    );
                    Assert.Equal(expectedTimePeriod.Period, TimePeriodFormatter.FormatFromCsv(actualTimePeriod.Period));
                }
            );
        }

        [Fact]
        public async Task DuckDbDataTable_LocationOptionsWithSameCodeAndLabelAcrossLevels_NoDuplicateRows()
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            // The ward and parliamentary constituency options share the same code and
            // label ('z' / 'Unknown'). Each row must only be matched to the option for
            // its own geographic level, otherwise rows are duplicated.
            const string csvData = """
                time_period,time_identifier,geographic_level,country_code,country_name,pcon_code,pcon_name,ward_code,ward_name,school_type,headcount
                2025,Academic year,Ward,E92000001,England,z,Unknown,z,Unknown,Primary,10
                2025,Academic year,Ward,E92000001,England,E14001063,Barnsley North,z,Unknown,Primary,20
                2025,Academic year,Ward,E92000001,England,E14001063,Barnsley North,E05000979,Central,Primary,30
                """;

            const string csvMetadata = """
                col_name,col_type,label,indicator_grouping,indicator_unit,indicator_dp,filter_hint,filter_grouping_column,filter_default
                headcount,Indicator,Headcount,,,,,,
                school_type,Filter,School type,,,,,,
                """;

            var pathResolver = fixture.GetDataSetVersionPathResolver();
            Directory.CreateDirectory(pathResolver.DirectoryPath(dataSetVersion));

            await using (var fileStream = File.Create(pathResolver.CsvDataPath(dataSetVersion)))
            await using (var gzipStream = new GZipStream(fileStream, CompressionMode.Compress))
            await using (var writer = new StreamWriter(gzipStream))
            {
                await writer.WriteAsync(csvData);
            }

            await File.WriteAllTextAsync(pathResolver.CsvMetadataPath(dataSetVersion), csvMetadata);

            await fixture.ImportMetadataFunction.ImportMetadata(instanceId, CancellationToken.None);
            await fixture.ImportDataFunction.ImportData(instanceId, CancellationToken.None);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var rows = (
                await duckDbConnection
                    .SqlBuilder(
                        $"""
                        SELECT
                            {DataTable.Ref().LocationId(GeographicLevel.ParliamentaryConstituency):raw} AS pcon_id,
                            {DataTable.Ref().LocationId(GeographicLevel.Ward):raw} AS ward_id
                        FROM '{DataTable.TableName:raw}'
                        """
                    )
                    .QueryAsync<(int PconId, int WardId)>()
            ).AsList();

            Assert.Equal(3, rows.Count);

            var options = (
                await duckDbConnection
                    .SqlBuilder($"SELECT * FROM '{LocationOptionsTable.TableName:raw}'")
                    .QueryAsync<ParquetLocationOption>()
            ).ToDictionary(o => o.Id);

            // Every row's location ids must reference options of the matching level.
            Assert.All(
                rows,
                row =>
                {
                    Assert.Equal(GeographicLevel.ParliamentaryConstituency.GetEnumValue(), options[row.PconId].Level);
                    Assert.Equal(GeographicLevel.Ward.GetEnumValue(), options[row.WardId].Level);
                }
            );
        }

        [Fact]
        public async Task DuckDbDataTable_SchoolAndCampusRows_CampusRowsReferenceTheirSchool()
        {
            var (dataSetVersion, instanceId) = await CommonTestDataUtils.CreateDataSetInitialVersion(
                fixture.GetPublicDataDbContext(),
                Stage.PreviousStage()
            );

            // Each school's total is a row with blank campus columns. Campus rows also fill in their
            // school's columns, so each campus row references both its campus and its school.
            // Test college C has no campuses. Both other schools have an 'Unassigned students' campus.
            const string csvData = """
                time_period,time_identifier,geographic_level,country_code,country_name,school_urn,school_laestab,school_name,campus_code,campus_name,school_type,headcount
                2025,Academic year,School,E92000001,England,130843,9384001,Test college A,,,Primary,100
                2025,Academic year,Campus,E92000001,England,130843,9384001,Test college A,M0781701,Main site,Primary,60
                2025,Academic year,Campus,E92000001,England,130843,9384001,Test college A,S0781700,Unassigned students,Primary,40
                2025,Academic year,School,E92000001,England,130844,9384002,Test college B,,,Primary,50
                2025,Academic year,Campus,E92000001,England,130844,9384002,Test college B,S0471800,Unassigned students,Primary,50
                2025,Academic year,School,E92000001,England,130845,9384003,Test college C,,,Primary,30
                """;

            const string csvMetadata = """
                col_name,col_type,label,indicator_grouping,indicator_unit,indicator_dp,filter_hint,filter_grouping_column,filter_default
                headcount,Indicator,Headcount,,,,,,
                school_type,Filter,School type,,,,,,
                """;

            var pathResolver = fixture.GetDataSetVersionPathResolver();
            Directory.CreateDirectory(pathResolver.DirectoryPath(dataSetVersion));

            await using (var fileStream = File.Create(pathResolver.CsvDataPath(dataSetVersion)))
            await using (var gzipStream = new GZipStream(fileStream, CompressionMode.Compress))
            await using (var writer = new StreamWriter(gzipStream))
            {
                await writer.WriteAsync(csvData);
            }

            await File.WriteAllTextAsync(pathResolver.CsvMetadataPath(dataSetVersion), csvMetadata);

            await fixture.ImportMetadataFunction.ImportMetadata(instanceId, CancellationToken.None);
            await fixture.ImportDataFunction.ImportData(instanceId, CancellationToken.None);

            await using var duckDbConnection = GetDuckDbConnection(dataSetVersion);

            var rows = (
                await duckDbConnection
                    .SqlBuilder(
                        $"""
                        SELECT
                            {DataTable.Ref().LocationId(GeographicLevel.School):raw} AS school_id,
                            {DataTable.Ref().LocationId(GeographicLevel.Campus):raw} AS campus_id
                        FROM '{DataTable.TableName:raw}'
                        """
                    )
                    .QueryAsync<(int SchoolId, int CampusId)>()
            ).AsList();

            Assert.Equal(6, rows.Count);

            var options = (
                await duckDbConnection
                    .SqlBuilder($"SELECT * FROM '{LocationOptionsTable.TableName:raw}'")
                    .QueryAsync<ParquetLocationOption>()
            ).ToDictionary(o => o.Id);

            var campusOptions = options.Values.Where(o => o.Level == GeographicLevel.Campus.GetEnumValue()).ToList();

            Assert.Equal(["M0781701", "S0471800", "S0781700"], campusOptions.Select(o => o.Code).Order());

            // Every row references its school.
            Assert.All(rows, row => Assert.Equal(GeographicLevel.School.GetEnumValue(), options[row.SchoolId].Level));

            var schoolTotalRows = rows.Where(row => row.CampusId == 0).ToList();
            var campusRows = rows.Where(row => row.CampusId != 0).ToList();

            Assert.Equal(3, schoolTotalRows.Count);
            Assert.Equal(3, campusRows.Count);

            Assert.All(
                campusRows,
                row => Assert.Equal(GeographicLevel.Campus.GetEnumValue(), options[row.CampusId].Level)
            );

            // Campus rows for a school share the school's location id, so a query for
            // the school returns its campus rows as well as its total row.
            var campusUrnsByCode = campusRows.ToDictionary(
                row => options[row.CampusId].Code!,
                row => options[row.SchoolId].Urn
            );

            Assert.Equal("130843", campusUrnsByCode["M0781701"]);
            Assert.Equal("130843", campusUrnsByCode["S0781700"]);
            Assert.Equal("130844", campusUrnsByCode["S0471800"]);
        }

        private async Task ImportData(ProcessorTestData testData, DataSetVersion dataSetVersion, Guid instanceId)
        {
            CommonTestDataUtils.SetupCsvDataFilesForDataSetVersion(
                fixture.GetDataSetVersionPathResolver(),
                testData,
                dataSetVersion
            );

            // Prepare the metadata before calling the ImportData function
            await fixture.ImportMetadataFunction.ImportMetadata(instanceId, CancellationToken.None);

            await fixture.ImportDataFunction.ImportData(instanceId, CancellationToken.None);
        }
    }

    private DuckDbConnection GetDuckDbConnection(DataSetVersion dataSetVersion)
    {
        return DuckDbConnection.CreateFileConnectionReadOnly(
            fixture.GetDataSetVersionPathResolver().DuckDbPath(dataSetVersion)
        );
    }
}
