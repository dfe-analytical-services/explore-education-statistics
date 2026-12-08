#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.DataImportStatus;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;

public class DataImportService(IDbContextSupplier dbContextSupplier, ILogger<DataImportService> logger)
    : IDataImportService
{
    public async Task FailImport(Guid id, List<DataImportError> errors)
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();

        var import = await contentDbContext.DataImports.SingleAsync(d => d.Id == id);

        if (import.Status != COMPLETE && import.Status != FAILED)
        {
            contentDbContext.Update(import);
            import.Status = FAILED;
            import.Errors.AddRange(errors);

            await contentDbContext.SaveChangesAsync();
        }
    }

    public async Task FailImport(Guid id, params string[] errors)
    {
        await FailImport(id, errors.Select(error => new DataImportError(error)).ToList());
    }

    public async Task<DataImport> GetImport(Guid id)
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();
        return await contentDbContext
            .DataImports.AsNoTracking()
            .Include(import => import.Errors)
            .Include(import => import.File)
            .Include(import => import.MetaFile)
            .SingleAsync(import => import.Id == id);
    }

    public async Task<DataImportStatus> GetImportStatus(Guid id)
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();
        var import = await contentDbContext.DataImports.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id);

        return import?.Status ?? NOT_FOUND;
    }

    public async Task Update(
        Guid id,
        int? expectedImportedRows = null,
        int? totalRows = null,
        HashSet<GeographicLevel>? geographicLevels = null,
        int? importedRows = null,
        int? lastProcessedRowIndex = null
    )
    {
        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();
        var import = await contentDbContext.DataImports.SingleAsync(import => import.Id == id);
        contentDbContext.Update(import);

        import.ExpectedImportedRows = expectedImportedRows ?? import.ExpectedImportedRows;
        import.TotalRows = totalRows ?? import.TotalRows;
        import.GeographicLevels = geographicLevels ?? import.GeographicLevels;
        import.ImportedRows = importedRows ?? import.ImportedRows;
        import.LastProcessedRowIndex = lastProcessedRowIndex ?? import.LastProcessedRowIndex;

        await contentDbContext.SaveChangesAsync();
    }

    public async Task UpdateStatus(Guid id, DataImportStatus newStatus, double percentageComplete)
    {
        await using var context = dbContextSupplier.CreateDbContext<ContentDbContext>();

        var import = await context.DataImports.Include(i => i.File).SingleAsync(i => i.Id == id);

        var filename = import.File.Filename;

        var percentageCompleteBefore = import.StagePercentageComplete;
        var percentageCompleteAfter = (int)Math.Clamp(percentageComplete, 0, 100);

        // Ignore updating if already finished, or in the process of aborting and this status update isn't a
        // finishing status update.
        if (import.Status.IsFinished() || (import.Status.IsAborting() && !newStatus.IsFinished()))
        {
            logger.LogWarning(
                "Update: {Filename} {ImportStatus} ({PercentageCompleteBefore}%) -> "
                    + "{NewStatus} ({PercentageCompleteAfter}%) ignored as this import is already in finished or "
                    + "completed state state {FinishedImportStatus}",
                filename,
                import.Status,
                percentageCompleteBefore,
                newStatus,
                percentageCompleteAfter,
                import.Status
            );

            return;
        }

        // Ignore updating to an equal percentage complete (after rounding) at the same status without logging it
        if (import.Status == newStatus && percentageCompleteBefore == percentageCompleteAfter)
        {
            return;
        }

        logger.LogInformation(
            "Update: {Filename} {ImportStatus} ({PercentageCompleteBefore}%) -> {NewStatus} ({PercentageCompleteAfter}%)",
            filename,
            import.Status,
            percentageCompleteBefore,
            newStatus,
            percentageCompleteAfter
        );

        import.StagePercentageComplete = percentageCompleteAfter;
        import.Status = newStatus;
        context.DataImports.Update(import);
        await context.SaveChangesAsync();
    }

    public async Task WriteDataSetFileMeta(DataImport import)
    {
        var subjectId = import.SubjectId;

        await using var contentDbContext = dbContextSupplier.CreateDbContext<ContentDbContext>();
        await using var statisticsDbContext = dbContextSupplier.CreateDbContext<StatisticsDbContext>();

        var observations = statisticsDbContext.Observation.AsNoTracking().Where(o => o.SubjectId == subjectId);

        var importedGeographicLevels = observations.Select(o => o.Location.GeographicLevel).Distinct().ToList();

        var timePeriods = observations
            .Select(o => new { o.Year, o.TimeIdentifier })
            .Distinct()
            .OrderBy(o => o.Year)
            .ThenBy(o => o.TimeIdentifier)
            .ToList()
            .Select(tp => new TimePeriodRangeBoundMeta
            {
                Period = tp.Year.ToString(),
                TimeIdentifier = tp.TimeIdentifier,
            })
            .ToList();

        var filters = await statisticsDbContext
            .Filter.AsNoTracking()
            .Where(f => f.SubjectId == subjectId)
            .OrderBy(f => f.Label)
            .Select(f => new FilterMeta
            {
                Id = f.Id,
                Label = f.Label,
                Hint = f.Hint,
                ColumnName = f.Name,
                ParentFilter = f.ParentFilter,
            })
            .ToListAsync();

        var indicators = await statisticsDbContext
            .Indicator.AsNoTracking()
            .Where(i => i.IndicatorGroup.SubjectId == subjectId)
            .Select(i => new IndicatorMeta
            {
                Id = i.Id,
                Label = i.Label,
                ColumnName = i.Name,
            })
            .OrderBy(i => i.Label)
            .ToListAsync();

        var dataSetFileMeta = new DataSetFileMeta
        {
            NumDataFileRows = import.TotalRows!.Value,
            TimePeriodRange = new TimePeriodRangeMeta { Start = timePeriods.First(), End = timePeriods.Last() },
            Filters = filters,
            Indicators = indicators,
        };

        var file = contentDbContext.Files.Single(f => f.Type == FileType.Data && f.SubjectId == subjectId);
        file.DataSetFileMeta = dataSetFileMeta;

        var csvGeographicLevels = import.GeographicLevels!;
        var dataSetFileVersionGeographicLevels = csvGeographicLevels
            .OrderBy(gl => gl)
            .Select(gl => new DataSetFileVersionGeographicLevel
            {
                DataSetFileVersionId = import.FileId,
                GeographicLevel = gl,
                CsvOnly = !importedGeographicLevels.Contains(gl),
            })
            .ToList();
        contentDbContext.DataSetFileVersionGeographicLevels.AddRange(dataSetFileVersionGeographicLevels);

        file.FilterHierarchies = await GenerateFilterHierarchies(statisticsDbContext, filters);

        await contentDbContext.SaveChangesAsync();
    }

    public static async Task<List<DataSetFileFilterHierarchy>> GenerateFilterHierarchies(
        StatisticsDbContext statisticsDbContext,
        List<FilterMeta> filters
    )
    {
        var rootFilters = filters.Where(parentFilter =>
            parentFilter.ParentFilter == null
            && filters.Any(childFilter => parentFilter.ColumnName == childFilter.ParentFilter)
        );

        var hierarchies = new List<DataSetFileFilterHierarchy>();

        foreach (var rootFilter in rootFilters)
        {
            var hierarchy = await GenerateFilterHierarchy(statisticsDbContext, rootFilter, filters);
            hierarchies.Add(hierarchy);
        }

        return hierarchies;
    }

    private static async Task<DataSetFileFilterHierarchy> GenerateFilterHierarchy(
        StatisticsDbContext statisticsDbContext,
        FilterMeta rootFilter,
        List<FilterMeta> filters
    )
    {
        var filterIds = new List<Guid> { rootFilter.Id };
        FilterMeta? childFilter = filters.Single(f => f.ParentFilter == rootFilter.ColumnName);

        while (childFilter != null)
        {
            filterIds.Add(childFilter.Id);
            var parentFilterColumnName = childFilter.ColumnName;
            childFilter = filters.SingleOrDefault(f => f.ParentFilter == parentFilterColumnName);
        }

        var pathsQuery = statisticsDbContext
            .ObservationFilterItem.AsNoTracking()
            .Where(ofi => ofi.FilterId == rootFilter.Id)
            .Select(ofi => new ObservationFilterItemPath
            {
                ObservationId = ofi.ObservationId,
                Path = ofi.FilterItemId.ToString(),
            });

        foreach (var filterId in filterIds.Skip(1))
        {
            pathsQuery = pathsQuery.Join(
                statisticsDbContext.ObservationFilterItem.AsNoTracking().Where(ofi => ofi.FilterId == filterId),
                path => path.ObservationId,
                ofi => ofi.ObservationId,
                (path, ofi) =>
                    new ObservationFilterItemPath
                    {
                        ObservationId = path.ObservationId,
                        Path = path.Path + "," + ofi.FilterItemId.ToString(),
                    }
            );
        }

        var paths = (await pathsQuery.Select(path => path.Path).Distinct().ToListAsync())
            .Select(path => path.Split(',').Select(Guid.Parse).ToList())
            .ToList();

        var tiers = Enumerable
            .Range(0, filterIds.Count - 1)
            .Select(tier =>
                paths
                    .GroupBy(path => string.Join(',', path.Take(tier + 1)))
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(path => path[tier + 1]).Distinct().ToList()
                    )
            )
            .ToList();

        return new DataSetFileFilterHierarchy(FilterIds: filterIds, Tiers: tiers);
    }

    private class ObservationFilterItemPath
    {
        public Guid ObservationId { get; init; }

        public string Path { get; init; } = string.Empty;
    }
}
