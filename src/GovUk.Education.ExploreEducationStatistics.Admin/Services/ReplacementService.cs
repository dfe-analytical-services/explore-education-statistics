#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Cache;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Chart;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationUtils;
using IReleaseVersionService = GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.IReleaseVersionService;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class ReplacementService(
    ContentDbContext contentDbContext,
    StatisticsDbContext statisticsDbContext,
    IReleaseVersionService releaseVersionService,
    IReleaseFileRepository releaseFileRepository,
    IReplacementPlanService replacementPlanService,
    ICacheKeyService cacheKeyService,
    IPrivateBlobCacheService privateCacheService
) : IReplacementService
{
    public async Task<Either<ActionResult, Unit>> Replace(
        Guid releaseVersionId,
        Guid originalFileId,
        CancellationToken cancellationToken = default
    )
    {
        return await releaseFileRepository
            .CheckLinkedOriginalAndReplacementReleaseFilesExist(
                releaseVersionId: releaseVersionId,
                originalFileId: originalFileId
            )
            .OnSuccessCombineWith(async releaseFiles =>
            {
                var originalReleaseFile = releaseFiles.originalReleaseFile;
                var replacementReleaseFile = releaseFiles.replacementReleaseFile;

                return await replacementPlanService.GenerateReplacementPlan(
                    originalReleaseFile: originalReleaseFile,
                    replacementReleaseFile: replacementReleaseFile,
                    cancellationToken: cancellationToken
                );
            })
            .OnSuccess(releaseFilesAndPlan =>
            {
                var ((originalReleaseFile, replacementReleaseFile), plan) = releaseFilesAndPlan;
                if (!plan.Valid)
                {
                    return new Either<
                        ActionResult,
                        (
                            ReleaseFile originalReleaseFile,
                            ReleaseFile replacementReleaseFile,
                            DataReplacementPlanViewModel plan
                        )
                    >(ValidationActionResult(ReplacementMustBeValid));
                }

                var replacementImportHasCompleted = contentDbContext.DataImports.Any(import =>
                    import.FileId == replacementReleaseFile.FileId && import.Status == DataImportStatus.COMPLETE
                );
                if (!replacementImportHasCompleted)
                {
                    return ValidationActionResult(ReplacementImportMustBeComplete);
                }

                return (originalReleaseFile, replacementReleaseFile, plan);
            })
            .OnSuccess(async releaseFilesAndPlan =>
            {
                var originalReleaseFile = releaseFilesAndPlan.originalReleaseFile;
                var replacementReleaseFile = releaseFilesAndPlan.replacementReleaseFile;
                var plan = releaseFilesAndPlan.plan;

                contentDbContext.Update(originalReleaseFile);
                contentDbContext.Update(replacementReleaseFile);

                var originalSubjectId = plan.OriginalSubjectId;
                var replacementSubjectId = plan.ReplacementSubjectId;

                await foreach (
                    var dataBlockPlan in plan.DataBlocks.ToAsyncEnumerable().WithCancellation(cancellationToken)
                )
                {
                    await InvalidateDataBlockCachedResults(
                        dataBlockVersionId: dataBlockPlan.Id,
                        releaseVersionId: releaseVersionId
                    );
                    await ReplaceLinksForDataBlock(dataBlockPlan, replacementSubjectId);
                }

                await foreach (
                    var footnotePlan in plan.Footnotes.ToAsyncEnumerable().WithCancellation(cancellationToken)
                )
                {
                    await ReplaceLinksForFootnote(
                        footnotePlan,
                        originalSubjectId,
                        replacementSubjectId,
                        cancellationToken
                    );
                }

                var mapping = contentDbContext.DataSetMappings.Single(mapping =>
                    mapping.OriginalDataFileId == originalReleaseFile.FileId
                    && mapping.ReplacementDataFileId == replacementReleaseFile.FileId
                );

                replacementReleaseFile.FilterSequence = await ReplaceFilterSequence(
                    originalReleaseFile,
                    replacementSubjectId,
                    mapping,
                    cancellationToken
                );
                replacementReleaseFile.IndicatorSequence = await ReplaceIndicatorSequence(
                    originalReleaseFile,
                    replacementSubjectId,
                    mapping,
                    cancellationToken
                );
                replacementReleaseFile.PairedIndicators = ReplacementServiceHelper.ReplacePairedIndicators(
                    originalReleaseFile.PairedIndicators,
                    mapping
                );
                replacementReleaseFile.Summary = originalReleaseFile.Summary; // Set Data guidance

                // To remove original, we first unlink the files. If we don't do this,
                // ReleaseVersionService.RemoveDataFiles will remove the replacement file as well!
                contentDbContext.Update(originalReleaseFile.File);
                contentDbContext.Update(replacementReleaseFile.File);
                originalReleaseFile.File.ReplacedById = null;
                replacementReleaseFile.File.ReplacingId = null;

                await contentDbContext.SaveChangesAsync(cancellationToken);
                await statisticsDbContext.SaveChangesAsync(cancellationToken); // For footnotes

                return await releaseVersionService.RemoveDataFiles(
                    releaseVersionId: releaseVersionId,
                    fileId: originalReleaseFile.FileId
                );
            });
    }

    private async Task ReplaceLinksForDataBlock(
        DataBlockReplacementPlanViewModel replacementPlan,
        Guid replacementSubjectId
    )
    {
        var dataBlockVersion = await contentDbContext.DataBlockVersions.SingleAsync(version =>
            version.Id == replacementPlan.Id
        );

        contentDbContext.DataBlockVersions.Update(dataBlockVersion);

        var filterTargets = replacementPlan
            .Filters.Where(plan => plan.Value.Target != null)
            .ToDictionary(plan => plan.Value.Id, plan => plan.Value.Target!.Value);
        var filterItemTargets = replacementPlan
            .Filters.SelectMany(filter => filter.Value.Groups.SelectMany(group => group.Value.Items))
            .ToDictionary(ReplacementPlanOriginalId, ReplacementPlanTargetId);
        var indicatorTargets = replacementPlan
            .IndicatorGroups.SelectMany(group => group.Value.Indicators)
            .ToDictionary(ReplacementPlanOriginalId, ReplacementPlanTargetId);
        var locationTargets = replacementPlan
            .Locations.Values.SelectMany(group => group.LocationAttributes)
            .ToDictionary(ReplacementPlanOriginalId, ReplacementPlanTargetId);

        dataBlockVersion.Query.SubjectId = replacementSubjectId;

        ReplaceDataBlockQuery(
            dataBlockVersion,
            filterTargets: filterTargets,
            filterItemTargets: filterItemTargets,
            indicatorTargets: indicatorTargets,
            locationTargets: locationTargets
        );
        ReplaceDataBlockTableHeaders(
            dataBlockVersion,
            filterItemTargets: filterItemTargets,
            indicatorTargets: indicatorTargets,
            locationTargets: locationTargets
        );
        ReplaceDataBlockCharts(
            dataBlockVersion,
            filterItemTargets: filterItemTargets,
            indicatorTargets: indicatorTargets,
            locationTargets: locationTargets
        );
    }

    private static void ReplaceDataBlockQuery(
        DataBlockVersion dataBlockVersion,
        IReadOnlyDictionary<Guid, Guid> filterTargets,
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets
    )
    {
        // filters
        dataBlockVersion.Query.Filters = dataBlockVersion
            .Query.GetNonHierarchicalFilterItemIds()
            .Select(originalFilterItemId => filterItemTargets[originalFilterItemId])
            .ToList();

        // filter hierarchies
        var originalFilterHierarchiesOptions = dataBlockVersion.Query.FilterHierarchiesOptions;
        dataBlockVersion.Query.FilterHierarchiesOptions =
            originalFilterHierarchiesOptions == null || originalFilterHierarchiesOptions.Count == 0
                ? null
                : originalFilterHierarchiesOptions
                    .Select(originalHierarchyOptions =>
                    {
                        var originalOptions = originalHierarchyOptions.Options;
                        var replacementOptions = originalOptions
                            .Select(originalOption =>
                                // A filter hierarchy option (which represents a single checkbox in the UI) is an array
                                // of filterItemIds. Each filterItemId in an option relates to one specific filter/tier
                                originalOption
                                    .Select(originalFilterItemId => filterItemTargets[originalFilterItemId])
                                    .ToList()
                            )
                            .ToList();

                        var replacementFilterId = filterTargets[originalHierarchyOptions.LeafFilterId];
                        return new FilterHierarchyOptions
                        {
                            LeafFilterId = replacementFilterId,
                            Options = replacementOptions,
                        };
                    })
                    .ToList();

        // indicators
        dataBlockVersion.Query.Indicators = dataBlockVersion
            .Query.Indicators.Select(originalIndicatorId => indicatorTargets[originalIndicatorId])
            .ToList();

        // locations
        dataBlockVersion.Query.LocationIds = dataBlockVersion
            .Query.LocationIds.Select(originalLocationId => locationTargets[originalLocationId])
            .Distinct()
            .ToList();
    }

    private static void ReplaceDataBlockTableHeaders(
        DataBlockVersion dataBlockVersion,
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets
    )
    {
        var tableHeaders = dataBlockVersion.Table.TableHeaders;

        // Replace Columns
        ReplaceDataBlockTableHeaders(
            tableHeaders.Columns.FilterByType(TableHeaderType.Filter),
            dataBlockVersion,
            filterItemTargets
        );
        ReplaceDataBlockTableHeaders(
            tableHeaders.Columns.FilterByType(TableHeaderType.Indicator),
            dataBlockVersion,
            indicatorTargets
        );
        ReplaceDataBlockTableHeaders(
            tableHeaders.Columns.FilterByType(TableHeaderType.Location),
            dataBlockVersion,
            locationTargets
        );

        // Replace Rows
        ReplaceDataBlockTableHeaders(
            tableHeaders.Rows.FilterByType(TableHeaderType.Filter),
            dataBlockVersion,
            filterItemTargets
        );
        ReplaceDataBlockTableHeaders(
            tableHeaders.Rows.FilterByType(TableHeaderType.Indicator),
            dataBlockVersion,
            indicatorTargets
        );
        ReplaceDataBlockTableHeaders(
            tableHeaders.Rows.FilterByType(TableHeaderType.Location),
            dataBlockVersion,
            locationTargets
        );

        // Replace Column Groups
        tableHeaders.ColumnGroups.ForEach(group =>
        {
            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Filter),
                dataBlockVersion,
                filterItemTargets
            );

            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Indicator),
                dataBlockVersion,
                indicatorTargets
            );

            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Location),
                dataBlockVersion,
                locationTargets
            );
        });

        // Replace Row Groups
        tableHeaders.RowGroups.ForEach(group =>
        {
            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Filter),
                dataBlockVersion,
                filterItemTargets
            );

            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Indicator),
                dataBlockVersion,
                indicatorTargets
            );

            ReplaceDataBlockTableHeaders(
                group.FilterByType(TableHeaderType.Location),
                dataBlockVersion,
                locationTargets
            );
        });

        tableHeaders.Columns = DistinctTableHeaders(tableHeaders.Columns);
        tableHeaders.Rows = DistinctTableHeaders(tableHeaders.Rows);
        tableHeaders.ColumnGroups = tableHeaders.ColumnGroups.Select(DistinctTableHeaders).ToList();
        tableHeaders.RowGroups = tableHeaders.RowGroups.Select(DistinctTableHeaders).ToList();
    }

    private static List<TableHeader> DistinctTableHeaders(List<TableHeader> tableHeaders)
    {
        return tableHeaders.DistinctBy(tableHeader => (tableHeader.Type, tableHeader.Value)).ToList();
    }

    private static void ReplaceDataBlockTableHeaders(
        List<TableHeader> tableHeaders,
        DataBlockVersion dataBlockVersion,
        IReadOnlyDictionary<Guid, Guid> targets
    )
    {
        foreach (var tableHeader in tableHeaders)
        {
            if (Guid.TryParse(tableHeader.Value, out var idAsGuid))
            {
                if (targets.TryGetValue(idAsGuid, out var targetId))
                {
                    tableHeader.Value = targetId.ToString();
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} {tableHeader.Type} table header value: {idAsGuid}"
                    );
                }
            }
            else
            {
                throw new InvalidOperationException(
                    $"Expected Guid for dataBlock {dataBlockVersion.Id} {tableHeader.Type} table header value but found: {tableHeader.Value}"
                );
            }
        }
    }

    private static void ReplaceDataBlockCharts(
        DataBlockVersion dataBlockVersion,
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets
    )
    {
        dataBlockVersion.Charts.ForEach(chart =>
        {
            ReplaceChartMajorAxisDataSets(
                filterItemTargets: filterItemTargets,
                indicatorTargets: indicatorTargets,
                locationTargets: locationTargets,
                dataBlockVersion,
                chart
            );
            ReplaceChartLegendDataSets(
                filterItemTargets: filterItemTargets,
                indicatorTargets: indicatorTargets,
                locationTargets: locationTargets,
                dataBlockVersion,
                chart
            );
            if (chart is MapChart mapChart)
            {
                ReplaceMapChartDataSetConfigs(
                    filterItemTargets: filterItemTargets,
                    indicatorTargets: indicatorTargets,
                    locationTargets: locationTargets,
                    dataBlockVersion,
                    mapChart
                );
            }
        });
    }

    private static void ReplaceMapChartDataSetConfigs(
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets,
        DataBlockVersion dataBlockVersion,
        MapChart mapChart
    )
    {
        mapChart.Map.DataSetConfigs.ForEach(dataSetConfig =>
        {
            var dataSet = dataSetConfig.DataSet;

            dataSet.Filters = dataSet
                .Filters.Select(filter =>
                {
                    if (filterItemTargets.TryGetValue(filter, out var targetFilterId))
                    {
                        return targetFilterId;
                    }

                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set config filter: {filter}"
                    );
                })
                .ToList();

            if (
                dataSet.Indicator.HasValue
                && indicatorTargets.TryGetValue(dataSet.Indicator.Value, out var targetIndicatorId)
            )
            {
                dataSet.Indicator = targetIndicatorId;
            }
            else
            {
                throw new InvalidOperationException(
                    $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set config indicator: {dataSet.Indicator}"
                );
            }

            if (dataSet.Location != null)
            {
                if (locationTargets.TryGetValue(dataSet.Location.Value, out var targetLocationId))
                {
                    dataSet.Location.Value = targetLocationId;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set config location: {dataSet.Location.Value}"
                    );
                }
            }
        });

        mapChart.Map.DataSetConfigs = mapChart
            .Map.DataSetConfigs.DistinctBy(dataSetConfig => ChartDataSetKey(dataSetConfig.DataSet))
            .ToList();
    }

    private static void ReplaceChartLegendDataSets(
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets,
        DataBlockVersion dataBlockVersion,
        IChart chart
    )
    {
        chart.Legend?.Items.ForEach(item =>
        {
            var dataSet = item.DataSet;

            dataSet.Filters = dataSet
                .Filters.Select(filter =>
                {
                    if (filterItemTargets.TryGetValue(filter, out var targetFilterId))
                    {
                        return targetFilterId;
                    }

                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart legend data set filter: {filter}"
                    );
                })
                .ToList();

            if (dataSet.Indicator.HasValue)
            {
                if (indicatorTargets.TryGetValue(dataSet.Indicator.Value, out var targetIndicatorId))
                {
                    dataSet.Indicator = targetIndicatorId;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart legend data set indicator: {dataSet.Indicator}"
                    );
                }
            }

            if (dataSet.Location != null)
            {
                if (locationTargets.TryGetValue(dataSet.Location.Value, out var targetLocationId))
                {
                    dataSet.Location.Value = targetLocationId;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart legend data set location: {dataSet.Location.Value}"
                    );
                }
            }
        });

        if (chart.Legend != null)
        {
            chart.Legend.Items = chart.Legend.Items.DistinctBy(item => ChartDataSetKey(item.DataSet)).ToList();
        }
    }

    private static void ReplaceChartMajorAxisDataSets(
        IReadOnlyDictionary<Guid, Guid> filterItemTargets,
        IReadOnlyDictionary<Guid, Guid> indicatorTargets,
        IReadOnlyDictionary<Guid, Guid> locationTargets,
        DataBlockVersion dataBlockVersion,
        IChart chart
    )
    {
        chart
            .Axes?.GetValueOrDefault("major")
            ?.DataSets.ForEach(dataSet =>
            {
                dataSet.Filters = dataSet
                    .Filters.Select(filter =>
                    {
                        if (filterItemTargets.TryGetValue(filter, out var targetFilterId))
                        {
                            return targetFilterId;
                        }

                        throw new InvalidOperationException(
                            $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set filter: {filter}"
                        );
                    })
                    .ToList();

                if (
                    dataSet.Indicator.HasValue
                    && indicatorTargets.TryGetValue(dataSet.Indicator.Value, out var targetIndicatorId)
                )
                {
                    dataSet.Indicator = targetIndicatorId;
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set indicator: {dataSet.Indicator}"
                    );
                }

                if (dataSet.Location != null)
                {
                    if (locationTargets.TryGetValue(dataSet.Location.Value, out var targetLocationId))
                    {
                        dataSet.Location.Value = targetLocationId;
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            $"Expected target replacement value for dataBlockVersion {dataBlockVersion.Id} chart data set location: {dataSet.Location.Value}"
                        );
                    }
                }
            });

        var majorAxis = chart.Axes?.GetValueOrDefault("major");

        if (majorAxis != null)
        {
            majorAxis.DataSets = majorAxis.DataSets.DistinctBy(dataSet => ChartDataSetKey(dataSet)).ToList();
        }
    }

    private static (Guid?, string, string?, Guid?, string?) ChartDataSetKey(ChartBaseDataSet dataSet)
    {
        return (
            dataSet.Indicator,
            string.Join(",", dataSet.Filters.Order()),
            dataSet.Location?.Level,
            dataSet.Location?.Value,
            dataSet.TimePeriod
        );
    }

    private async Task ReplaceLinksForFootnote(
        FootnoteReplacementPlanViewModel replacementPlan,
        Guid originalSubjectId,
        Guid replacementSubjectId,
        CancellationToken cancellationToken
    )
    {
        await ReplaceFootnoteSubject(replacementPlan.Id, originalSubjectId, replacementSubjectId);

        await foreach (var plan in replacementPlan.Filters.ToAsyncEnumerable().WithCancellation(cancellationToken))
        {
            await ReplaceFootnoteFilter(replacementPlan.Id, plan, replacementSubjectId);
        }

        await foreach (var plan in replacementPlan.FilterGroups.ToAsyncEnumerable().WithCancellation(cancellationToken))
        {
            await ReplaceFootnoteFilterGroup(replacementPlan.Id, plan, replacementSubjectId);
        }

        await foreach (var plan in replacementPlan.FilterItems.ToAsyncEnumerable().WithCancellation(cancellationToken))
        {
            await ReplaceFootnoteFilterItem(replacementPlan.Id, plan, replacementSubjectId);
        }

        await foreach (
            var plan in replacementPlan
                .IndicatorGroups.SelectMany(group => group.Value.Indicators)
                .ToAsyncEnumerable()
                .WithCancellation(cancellationToken)
        )
        {
            await ReplaceIndicatorFootnote(replacementPlan.Id, plan, replacementSubjectId);
        }
    }

    private async Task ReplaceFootnoteSubject(Guid footnoteId, Guid originalSubjectId, Guid replacementSubjectId)
    {
        var subjectFootnote = await statisticsDbContext
            .SubjectFootnote.AsQueryable()
            .Where(f => f.FootnoteId == footnoteId && f.SubjectId == originalSubjectId)
            .SingleOrDefaultAsync();

        if (subjectFootnote != null)
        {
            statisticsDbContext.Remove(subjectFootnote);
            await statisticsDbContext.SubjectFootnote.AddAsync(
                new SubjectFootnote { FootnoteId = footnoteId, SubjectId = replacementSubjectId }
            );
        }
    }

    private async Task ReplaceFootnoteFilter(
        Guid footnoteId,
        TargetableReplacementViewModel plan,
        Guid replacementSubjectId
    )
    {
        var filterFootnote = await statisticsDbContext
            .FilterFootnote.AsQueryable()
            .SingleAsync(f => f.FootnoteId == footnoteId && f.FilterId == plan.Id);

        statisticsDbContext.Remove(filterFootnote);
        await statisticsDbContext.FilterFootnote.AddAsync(
            new FilterFootnote
            {
                FootnoteId = footnoteId,
                FilterId = plan.TargetValue,
                SubjectId = replacementSubjectId,
            }
        );
    }

    private async Task ReplaceFootnoteFilterGroup(
        Guid footnoteId,
        TargetableReplacementViewModel plan,
        Guid replacementSubjectId
    )
    {
        var filterGroupFootnote = await statisticsDbContext
            .FilterGroupFootnote.AsQueryable()
            .SingleAsync(f => f.FootnoteId == footnoteId && f.FilterGroupId == plan.Id);

        var replacementFilterGroup = await statisticsDbContext.FilterGroup.SingleAsync(filterGroup =>
            filterGroup.Id == plan.TargetValue
        );

        statisticsDbContext.Remove(filterGroupFootnote);
        await statisticsDbContext.FilterGroupFootnote.AddAsync(
            new FilterGroupFootnote
            {
                FootnoteId = footnoteId,
                FilterGroupId = plan.TargetValue,
                FilterId = replacementFilterGroup.FilterId,
                SubjectId = replacementSubjectId,
            }
        );
    }

    private async Task ReplaceFootnoteFilterItem(
        Guid footnoteId,
        TargetableReplacementViewModel plan,
        Guid replacementSubjectId
    )
    {
        var filterItemFootnote = await statisticsDbContext
            .FilterItemFootnote.AsQueryable()
            .SingleAsync(f => f.FootnoteId == footnoteId && f.FilterItemId == plan.Id);

        var replacementFilterItem = await statisticsDbContext
            .FilterItem.Include(filterItem => filterItem.FilterGroup)
            .SingleAsync(filterItem => filterItem.Id == plan.TargetValue);

        statisticsDbContext.Remove(filterItemFootnote);
        await statisticsDbContext.FilterItemFootnote.AddAsync(
            new FilterItemFootnote
            {
                FootnoteId = footnoteId,
                FilterItemId = plan.TargetValue,
                FilterGroupId = replacementFilterItem.FilterGroupId,
                FilterId = replacementFilterItem.FilterGroup.FilterId,
                SubjectId = replacementSubjectId,
            }
        );
    }

    private async Task ReplaceIndicatorFootnote(
        Guid footnoteId,
        TargetableReplacementViewModel plan,
        Guid replacementSubjectId
    )
    {
        var indicatorFootnote = await statisticsDbContext
            .IndicatorFootnote.AsQueryable()
            .SingleAsync(f => f.FootnoteId == footnoteId && f.IndicatorId == plan.Id);

        var replacementIndicator = await statisticsDbContext.Indicator.SingleAsync(indicator =>
            indicator.Id == plan.TargetValue
        );

        statisticsDbContext.Remove(indicatorFootnote);
        await statisticsDbContext.IndicatorFootnote.AddAsync(
            new IndicatorFootnote
            {
                FootnoteId = footnoteId,
                IndicatorId = plan.TargetValue,
                IndicatorGroupId = replacementIndicator.IndicatorGroupId,
                SubjectId = replacementSubjectId,
            }
        );
    }

    private async Task<List<FilterSequenceEntry>?> ReplaceFilterSequence(
        ReleaseFile originalReleaseFile,
        Guid replacementSubjectId,
        DataSetMapping mapping,
        CancellationToken cancellationToken
    )
    {
        // If the sequence is null then leave it so we continue to fallback to ordering by label alphabetically
        if (originalReleaseFile.FilterSequence == null)
        {
            return null;
        }

        var replacementFilters = await statisticsDbContext
            .Filter.AsNoTracking()
            .Include(f => f.FilterGroups)
                .ThenInclude(g => g.FilterItems)
            .Where(f => f.SubjectId == replacementSubjectId)
            .ToListAsync(cancellationToken);

        return ReplacementServiceHelper.ReplaceFilterSequence(
            originalSequence: originalReleaseFile.FilterSequence,
            mapping: mapping,
            replacementFilters
        );
    }

    private async Task<List<IndicatorGroupSequenceEntry>?> ReplaceIndicatorSequence(
        ReleaseFile originalReleaseFile,
        Guid replacementSubjectId,
        DataSetMapping mapping,
        CancellationToken cancellationToken
    )
    {
        // If the sequence is null then leave it so we continue to fallback to ordering by label alphabetically
        if (originalReleaseFile.IndicatorSequence is not { } originalSequence)
        {
            return null;
        }

        var replacementIndicatorGroups = await statisticsDbContext
            .IndicatorGroup.AsNoTracking()
            .Include(ig => ig.Indicators)
            .Where(ig => ig.SubjectId == replacementSubjectId)
            .ToListAsync(cancellationToken);

        var originalGroupIdToLabelMap = mapping
            .IndicatorMappings.Values.Select(i => new { Id = i.OriginalGroupId, Label = i.OriginalGroupLabel })
            .Distinct()
            .ToDictionary(ig => ig.Id, ig => ig.Label);

        var replacementGroupLabelToIdMap = replacementIndicatorGroups.ToDictionary(ig => ig.Label, ig => ig.Id);

        return ReplacementServiceHelper.ReplaceIndicatorSequence(
            mapping: mapping,
            originalGroupIdToLabelMap: originalGroupIdToLabelMap,
            replacementGroupLabelToIdMap: replacementGroupLabelToIdMap,
            originalSequence: originalSequence,
            replacementIndicatorGroups
        );
    }

    private Task<Either<ActionResult, Unit>> InvalidateDataBlockCachedResults(
        Guid dataBlockVersionId,
        Guid releaseVersionId
    )
    {
        return cacheKeyService
            .CreateCacheKeyForDataBlock(releaseVersionId: releaseVersionId, dataBlockVersionId: dataBlockVersionId)
            .OnSuccessVoid(privateCacheService.DeleteItemAsync);
    }

    private static Guid ReplacementPlanOriginalId(TargetableReplacementViewModel plan)
    {
        return plan.Id;
    }

    private static Guid ReplacementPlanTargetId(TargetableReplacementViewModel plan)
    {
        return plan.TargetValue;
    }
}
