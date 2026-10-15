#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Parquet;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.StatsDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;

public class ParquetDataSetService(
    IDbContextSupplier dbContextSupplier,
    StatisticsDbDataSetFactory statisticsDbDataSetFactory,
    ParquetV1DataSetWriterFactory parquetV1DataSetWriterFactory,
    ILogger<ParquetDataSetService> logger
) : IParquetDataSetService
{
    public async Task SetHasParquet(Guid fileId, CancellationToken cancellationToken = default)
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();

        var file = await contentDbContext.Files.SingleAsync(f => f.Id == fileId, cancellationToken);
        file.HasParquet = true;

        await contentDbContext.SaveChangesAsync(cancellationToken);
    }
}
