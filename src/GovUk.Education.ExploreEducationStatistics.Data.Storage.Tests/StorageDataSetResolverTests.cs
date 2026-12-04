#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.ParquetV1;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.StatsDb;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests.Utils.StorageDataSetTestUtils;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests;

public abstract class StorageDataSetResolverTests
{
    public class ResolveTests : StorageDataSetResolverTests
    {
        [Fact]
        public async Task DataFileIsStatsDb_ReturnsStatisticsDbDataSet()
        {
            var subjectId = Guid.NewGuid();

            var contentDbContextId = await SeedDataAndMetadataFiles(subjectId);

            await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.Resolve(subjectId);

            var dataSet = Assert.IsType<StatisticsDbDataSet>(result);
            Assert.Equal(subjectId, dataSet.SubjectId);
            Assert.Null(dataSet.ParquetCopy);
        }

        [Fact]
        public async Task DataFileIsParquetV1_ReturnsParquetV1DataSet()
        {
            var subjectId = Guid.NewGuid();

            var contentDbContextId = await SeedDataAndMetadataFiles(subjectId, DataStorageVersion.ParquetV1);

            await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.Resolve(subjectId);

            var dataSet = Assert.IsType<ParquetV1DataSet>(result);
            Assert.Equal(subjectId, dataSet.SubjectId);
        }

        [Fact]
        public async Task NoDataFile_Throws()
        {
            var subjectId = Guid.NewGuid();

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => resolver.Resolve(subjectId));
            Assert.Contains(subjectId.ToString(), exception.Message);
        }
    }

    public class ResolveFileTests : StorageDataSetResolverTests
    {
        [Fact]
        public async Task DataFileIsStatsDb_ReturnsStatisticsDbDataSetWithoutQueryingFiles()
        {
            var dataFile = BuildDataFile(Guid.NewGuid());

            // Nothing is seeded, so a Files lookup would find no data file
            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = resolver.Resolve(dataFile);

            var dataSet = Assert.IsType<StatisticsDbDataSet>(result);
            Assert.Equal(dataFile.SubjectId, dataSet.SubjectId);
            Assert.Null(dataSet.ParquetCopy);
        }

        [Fact]
        public async Task DataFileIsStatsDbWithParquet_ReturnsStatisticsDbDataSetWithParquetCopy()
        {
            var dataFile = BuildDataFile(Guid.NewGuid(), hasParquet: true);

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = resolver.Resolve(dataFile);

            var dataSet = Assert.IsType<StatisticsDbDataSet>(result);
            Assert.Equal(dataFile.SubjectId, dataSet.ParquetCopy?.SubjectId);
        }

        [Fact]
        public async Task DataFileIsParquetV1_ReturnsParquetV1DataSetWithoutQueryingFiles()
        {
            var dataFile = BuildDataFile(Guid.NewGuid(), DataStorageVersion.ParquetV1);

            // Nothing is seeded, so a Files lookup would find no data file
            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = resolver.Resolve(dataFile);

            var dataSet = Assert.IsType<ParquetV1DataSet>(result);
            Assert.Equal(dataFile.SubjectId, dataSet.SubjectId);
        }

        [Fact]
        public async Task FileIsNotDataFile_Throws()
        {
            var file = BuildDataFile(Guid.NewGuid());
            file.Type = FileType.Metadata;

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var exception = Assert.Throws<ArgumentException>(() => resolver.Resolve(file));
            Assert.Contains(file.Id.ToString(), exception.Message);
        }

        [Fact]
        public async Task FileHasNoSubject_Throws()
        {
            var file = BuildDataFile(Guid.NewGuid());
            file.SubjectId = null;

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            Assert.Throws<ArgumentException>(() => resolver.Resolve(file));
        }

        [Fact]
        public async Task FileHasNoDataStorageVersion_Throws()
        {
            var file = BuildDataFile(Guid.NewGuid());
            file.DataStorageVersion = null;

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var exception = Assert.Throws<InvalidOperationException>(() => resolver.Resolve(file));
            Assert.Contains(file.Id.ToString(), exception.Message);
        }
    }

    public class TryResolveTests : StorageDataSetResolverTests
    {
        [Fact]
        public async Task DataFileIsStatsDbWithParquet_ReturnsStatisticsDbDataSetWithParquetCopy()
        {
            var subjectId = Guid.NewGuid();

            var contentDbContextId = await SeedDataAndMetadataFiles(subjectId, hasParquet: true);

            await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.TryResolve(subjectId);

            var dataSet = Assert.IsType<StatisticsDbDataSet>(result);
            Assert.Equal(subjectId, dataSet.ParquetCopy?.SubjectId);
        }

        [Fact]
        public async Task DataFileIsStatsDb_ReturnsStatisticsDbDataSet()
        {
            var subjectId = Guid.NewGuid();

            var contentDbContextId = await SeedDataAndMetadataFiles(subjectId);

            await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.TryResolve(subjectId);

            var dataSet = Assert.IsType<StatisticsDbDataSet>(result);
            Assert.Equal(subjectId, dataSet.SubjectId);
            Assert.Null(dataSet.ParquetCopy);
        }

        [Fact]
        public async Task DataFileIsParquetV1_ReturnsParquetV1DataSet()
        {
            var subjectId = Guid.NewGuid();

            var contentDbContextId = await SeedDataAndMetadataFiles(subjectId, DataStorageVersion.ParquetV1);

            await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.TryResolve(subjectId);

            var dataSet = Assert.IsType<ParquetV1DataSet>(result);
            Assert.Equal(subjectId, dataSet.SubjectId);
        }

        [Fact]
        public async Task NoDataFile_ReturnsNull()
        {
            var subjectId = Guid.NewGuid();

            await using var contentDbContext = InMemoryContentDbContext();
            await using var statisticsDbContext = InMemoryStatisticsDbContext();

            var resolver = BuildStorageDataSetResolver(contentDbContext, statisticsDbContext);

            var result = await resolver.TryResolve(subjectId);

            Assert.Null(result);
        }
    }

    private static async Task<string> SeedDataAndMetadataFiles(
        Guid subjectId,
        DataStorageVersion dataStorageVersion = DataStorageVersion.StatsDB,
        bool hasParquet = false
    )
    {
        var contentDbContextId = Guid.NewGuid().ToString();

        await using var contentDbContext = InMemoryContentDbContext(contentDbContextId);

        contentDbContext.Files.AddRange(
            BuildDataFile(subjectId, dataStorageVersion, hasParquet),
            new File
            {
                Id = Guid.NewGuid(),
                RootPath = Guid.NewGuid(),
                Filename = "data.meta.csv",
                SubjectId = subjectId,
                Type = FileType.Metadata,
            }
        );
        await contentDbContext.SaveChangesAsync();

        return contentDbContextId;
    }

    private static File BuildDataFile(
        Guid subjectId,
        DataStorageVersion dataStorageVersion = DataStorageVersion.StatsDB,
        bool hasParquet = false
    )
    {
        return new File
        {
            Id = Guid.NewGuid(),
            RootPath = Guid.NewGuid(),
            Filename = "data.csv",
            SubjectId = subjectId,
            Type = FileType.Data,
            DataStorageVersion = dataStorageVersion,
            HasParquet = hasParquet,
        };
    }
}
