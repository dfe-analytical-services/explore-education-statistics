#nullable enable
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Parquet;
using Microsoft.Extensions.DependencyInjection;

namespace GovUk.Education.ExploreEducationStatistics.Data.Storage.StatsDb;

public class StatisticsDbDataSetFactory(IServiceProvider serviceProvider)
{
    public StatisticsDbDataSet Create(Guid subjectId, ParquetV1DataSet? parquetCopy = null)
    {
        return parquetCopy is null
            ? ActivatorUtilities.CreateInstance<StatisticsDbDataSet>(serviceProvider, subjectId)
            : ActivatorUtilities.CreateInstance<StatisticsDbDataSet>(serviceProvider, subjectId, parquetCopy);
    }
}
