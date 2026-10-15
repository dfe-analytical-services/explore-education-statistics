#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Parquet.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests.Parquet;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests.Utils.StorageDataSetTestUtils;
using static Moq.MockBehavior;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Tests.Services;

public abstract class ParquetDataSetServiceTests : IDisposable
{
    private readonly string _contentDbContextId = Guid.NewGuid().ToString();
    private readonly string _statisticsDbContextId = Guid.NewGuid().ToString();

    private readonly ParquetTestDataSet _testDataSet = new();

    public void Dispose() => _testDataSet.Dispose();

    public class SetHasParquetTests : ParquetDataSetServiceTests
    {
        [Fact]
        public async Task HasParquetSet()
        {
            var file = await SeedDataSet(hasParquet: false, DataStorageVersion.ParquetV1);

            await BuildService(Mock.Of<IParquetDataSetWriter>(Strict)).SetHasParquet(file.Id);

            await using var contentDbContext = InMemoryContentDbContext(_contentDbContextId);

            Assert.True(contentDbContext.Files.Single(f => f.Id == file.Id).HasParquet);
        }
    }

    private async Task<File> SeedDataSet(
        bool hasParquet,
        DataStorageVersion dataStorageVersion = DataStorageVersion.StatsDB
    )
    {
        var file = new File
        {
            Id = Guid.NewGuid(),
            RootPath = Guid.NewGuid(),
            Filename = "data.csv",
            Type = FileType.Data,
            SubjectId = _testDataSet.SubjectId,
            DataStorageVersion = dataStorageVersion,
            HasParquet = hasParquet,
        };

        await using (var contentDbContext = InMemoryContentDbContext(_contentDbContextId))
        {
            contentDbContext.Files.Add(file);
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(_statisticsDbContextId))
        {
            statisticsDbContext.Filter.AddRange(_testDataSet.Filters);
            statisticsDbContext.IndicatorGroup.AddRange(_testDataSet.IndicatorGroups);
            statisticsDbContext.Location.AddRange(_testDataSet.Locations);
            statisticsDbContext.Observation.AddRange(_testDataSet.Observations);
            await statisticsDbContext.SaveChangesAsync();
        }

        return file;
    }

    private ParquetDataSetService BuildService(IParquetDataSetWriter writer)
    {
        var dbContextSupplier = new InMemoryDbContextSupplier(
            contentDbContextId: _contentDbContextId,
            statisticsDbContextId: _statisticsDbContextId
        );

        return new ParquetDataSetService(
            dbContextSupplier,
            BuildStatisticsDbDataSetFactory(InMemoryStatisticsDbContext(_statisticsDbContextId)),
            BuildParquetV1DataSetWriterFactory(
                InMemoryStatisticsDbContext(_statisticsDbContextId),
                new InMemoryDatabaseHelper(dbContextSupplier),
                writer,
                _testDataSet.PathResolver
            ),
            Mock.Of<ILogger<ParquetDataSetService>>()
        );
    }
}
