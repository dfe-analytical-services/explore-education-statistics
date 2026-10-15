#nullable enable

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;

public interface IParquetDataSetService
{
    /// <summary>
    /// Marks the data file as having parquet files.
    /// </summary>
    Task SetHasParquet(Guid fileId, CancellationToken cancellationToken = default);
}
