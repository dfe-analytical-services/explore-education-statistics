#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.ParquetV1;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.StatsDb;
using Microsoft.EntityFrameworkCore;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Storage;

public class StorageDataSetResolver(
    ContentDbContext contentDbContext,
    StatisticsDbDataSetFactory statisticsDbDataSetFactory,
    ParquetV1DataSetFactory parquetV1DataSetFactory
) : IStorageDataSetResolver
{
    public async Task<IStorageDataSet> Resolve(Guid subjectId, CancellationToken cancellationToken = default)
    {
        return await TryResolve(subjectId, cancellationToken)
            ?? throw new InvalidOperationException($"No data file found for subject {subjectId}");
    }

    public IStorageDataSet Resolve(File dataFile)
    {
        if (dataFile.Type != FileType.Data || dataFile.SubjectId is null)
        {
            throw new ArgumentException($"File {dataFile.Id} is not a data file linked to a subject", nameof(dataFile));
        }

        var subjectId = dataFile.SubjectId.Value;

        return BuildStorageDataSet(subjectId, dataFile.DataStorageVersion, dataFile.HasParquet)
            ?? throw new InvalidOperationException($"No data storage version recorded for data file {dataFile.Id}");
    }

    public async Task<IStorageDataSet?> TryResolve(Guid subjectId, CancellationToken cancellationToken = default)
    {
        var dataFile = await contentDbContext
            .Files.Where(file => file.SubjectId == subjectId && file.Type == FileType.Data)
            .Select(file => new { file.DataStorageVersion, file.HasParquet })
            .SingleOrDefaultAsync(cancellationToken);

        return BuildStorageDataSet(subjectId, dataFile?.DataStorageVersion, dataFile?.HasParquet ?? false);
    }

    private IStorageDataSet? BuildStorageDataSet(
        Guid subjectId,
        DataStorageVersion? dataStorageVersion,
        bool hasMigratedParquetCopy
    )
    {
        return dataStorageVersion switch
        {
            DataStorageVersion.StatsDB => statisticsDbDataSetFactory.Create(
                subjectId,
                parquetCopy: hasMigratedParquetCopy ? parquetV1DataSetFactory.Create(subjectId) : null
            ),
            DataStorageVersion.ParquetV1 => parquetV1DataSetFactory.Create(subjectId),
            null => null,
            _ => throw new NotSupportedException($"Data storage version {dataStorageVersion} is not supported"),
        };
    }
}
