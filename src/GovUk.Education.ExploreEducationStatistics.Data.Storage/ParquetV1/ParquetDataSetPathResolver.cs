#nullable enable
using GovUk.Education.ExploreEducationStatistics.Data.Storage.ParquetV1.Tables;

namespace GovUk.Education.ExploreEducationStatistics.Data.Storage.ParquetV1;

public class ParquetDataSetPathResolver(string basePath)
{
    public const string DataFilesDirectoryName = "data-files";
    public const string StagingDbFilename = "data.db";

    public string BasePath() => basePath;

    public string DirectoryPath(Guid subjectId) =>
        Path.Combine(BasePath(), DataFilesDirectoryName, subjectId.ToString());

    public string StagingDbPath(Guid subjectId) => Path.Combine(DirectoryPath(subjectId), StagingDbFilename);

    public string DataPath(Guid subjectId) => Path.Combine(DirectoryPath(subjectId), DataTable.ParquetFile);

    public string FilterOptionsPath(Guid subjectId) =>
        Path.Combine(DirectoryPath(subjectId), FilterOptionsTable.ParquetFile);

    public string FiltersPath(Guid subjectId) => Path.Combine(DirectoryPath(subjectId), FiltersTable.ParquetFile);

    public string IndicatorsPath(Guid subjectId) => Path.Combine(DirectoryPath(subjectId), IndicatorsTable.ParquetFile);

    public string LocationOptionsPath(Guid subjectId) =>
        Path.Combine(DirectoryPath(subjectId), LocationOptionsTable.ParquetFile);

    public string LocationsPath(Guid subjectId) => Path.Combine(DirectoryPath(subjectId), LocationsTable.ParquetFile);

    public string TimePeriodsPath(Guid subjectId) =>
        Path.Combine(DirectoryPath(subjectId), TimePeriodsTable.ParquetFile);
}
