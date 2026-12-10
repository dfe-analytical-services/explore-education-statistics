#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.ParquetV1;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.StatsDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;

public class ParquetDataSetService(
    IDbContextSupplier dbContextSupplier,
    StatisticsDbDataSetFactory statisticsDbDataSetFactory,
    ParquetV1DataSetWriterFactory parquetV1DataSetWriterFactory,
    ParquetV1DataSetFactory parquetV1DataSetFactory,
    IFileRepository fileRepository,
    DateTimeProvider dateTimeProvider,
    ILogger<ParquetDataSetService> logger
) : IParquetDataSetService
{
    private const int ExportBatchSize = 10_000;

    public async Task ExportStatsDbDataSet(Guid fileId, CancellationToken cancellationToken = default)
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();

        var file = await contentDbContext.Files.SingleAsync(
            f => f.Id == fileId && f.Type == FileType.Data,
            cancellationToken
        );

        if (file.HasParquet)
        {
            logger.LogInformation("Data file {FileId} already has parquet files - skipping export", fileId);
            return;
        }

        if (file.DataStorageVersion != DataStorageVersion.StatsDB || file.SubjectId is null)
        {
            throw new InvalidOperationException(
                $"Data file {fileId} is not stored in StatsDB so can't be exported to parquet"
            );
        }

        var subjectId = file.SubjectId.Value;

        if (!await fileRepository.ClaimParquetExport(fileId, dateTimeProvider.UtcNow, cancellationToken))
        {
            throw new InvalidOperationException($"Data file {fileId} is already being exported to parquet");
        }

        try
        {
            await WriteParquetFiles(contentDbContext, file, subjectId, cancellationToken);
        }
        catch
        {
            try
            {
                await parquetV1DataSetFactory.Create(subjectId).Delete();
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to delete the partial parquet export of data file {FileId}", fileId);
            }

            throw;
        }
        finally
        {
            try
            {
                await fileRepository.ReleaseParquetExport(fileId);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to release the parquet export claim on data file {FileId}", fileId);
            }
        }
    }

    private async Task WriteParquetFiles(
        ContentDbContext contentDbContext,
        File file,
        Guid subjectId,
        CancellationToken cancellationToken
    )
    {
        var fileId = file.Id;

        var statisticsDbDataSet = statisticsDbDataSetFactory.Create(subjectId);
        var dataSetWriter = parquetV1DataSetWriterFactory.Create(subjectId);

        var filters = await statisticsDbDataSet.ListFilters(includeItems: true, cancellationToken);
        var indicators = (await statisticsDbDataSet.ListIndicatorGroups(cancellationToken))
            .SelectMany(group => group.Indicators)
            .ToList();

        await dataSetWriter.WriteIndicators(indicators, cancellationToken);
        await dataSetWriter.WriteFilters(filters, cancellationToken);

        {
            var locations = await statisticsDbDataSet.ListLocations(cancellationToken: cancellationToken);
            await dataSetWriter.WriteLocations(locations, cancellationToken);
        }

        await dataSetWriter.StartObservations(filters, indicators, resumeFromCsvRow: null, cancellationToken);

        await using var statisticsDbContext = dbContextSupplier.CreateDbContext<StatisticsDbContext>();
        // EF buffers the whole result set under a retrying execution strategy, so stream through a context without one.
        await using var streamingStatisticsDbContext = dbContextSupplier.CreateDbContextDelegate<StatisticsDbContext>();

        var observations = streamingStatisticsDbContext
            .Observation.AsNoTracking()
            .Include(observation => observation.FilterItems)
            .Where(observation => observation.SubjectId == subjectId)
            .AsAsyncEnumerable();

        var batch = new List<Observation>(ExportBatchSize);
        var exportedCount = 0L;

        await foreach (var observation in observations.WithCancellation(cancellationToken))
        {
            batch.Add(observation);

            if (batch.Count == ExportBatchSize)
            {
                await dataSetWriter.AppendObservations(batch);
                exportedCount += batch.Count;
                batch.Clear();

                logger.LogInformation("Staged {Count} observations for data file {FileId}", exportedCount, fileId);
            }
        }

        if (batch.Count > 0)
        {
            await dataSetWriter.AppendObservations(batch);
        }

        var statsDbCount = await statisticsDbContext.Observation.LongCountAsync(
            observation => observation.SubjectId == subjectId,
            cancellationToken
        );
        var stagedCount = await dataSetWriter.CountObservations(cancellationToken);

        if (stagedCount != statsDbCount)
        {
            throw new InvalidOperationException(
                $"Staged {stagedCount} observations for data file {fileId} but StatsDB has {statsDbCount}"
            );
        }

        await dataSetWriter.Complete(cancellationToken);

        file.HasParquet = true;
        await contentDbContext.SaveChangesAsync(cancellationToken);

        await dataSetWriter.CleanUp(cancellationToken);
    }
}
