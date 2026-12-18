#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data.Query;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Options;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Utils;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Data.Services;

public class TableBuilderQueryOptimiser(IOptions<TableBuilderOptions> options) : ITableBuilderQueryOptimiser
{
    private const int MaxSelections = 5;

    private static async Task<int> GetMaximumTableCellCount(IStorageDataSet dataSet, FullTableQuery query)
    {
        var filterItemIds = query.GetFilterItemIds();

        List<int> countsOfFilterItemsByFilter;

        if (filterItemIds.Count == 0)
        {
            countsOfFilterItemsByFilter = [];
        }
        else
        {
            var filterItems = await dataSet.ListFilterItems(filterItemIds);

            var notFound = filterItemIds.Except(filterItems.Select(filterItem => filterItem.Id)).ToList();

            if (notFound.Count > 0)
            {
                throw new ArgumentException($"Could not find filter items: {notFound.JoinToString(", ")}");
            }

            countsOfFilterItemsByFilter = filterItems
                .GroupBy(filterItem => filterItem.FilterGroup.FilterId)
                .Select(grouping => grouping.Count())
                .ToList();
        }

        return TableBuilderUtils.MaximumTableCellCount(
            countOfIndicators: query.Indicators.Count(),
            countOfLocations: query.LocationIds.Count,
            countOfTimePeriods: TimePeriodUtil.Range(query.TimePeriod).Count,
            countsOfFilterItemsByFilter: countsOfFilterItemsByFilter
        );
    }

    public async Task<bool> IsCroppingRequired(IStorageDataSet dataSet, FullTableQuery query)
    {
        var maxCells = await GetMaximumTableCellCount(dataSet, query);
        return maxCells > options.Value.MaxTableCellsAllowed;
    }

    public async Task<FullTableQuery> CropQuery(
        IStorageDataSet dataSet,
        FullTableQuery query,
        CancellationToken cancellationToken
    )
    {
        if (query.TimePeriod is not null)
        {
            var timePeriods = TimePeriodUtil.Range(query.TimePeriod);

            if (timePeriods.Count > MaxSelections)
            {
                var croppedTimePeriods = timePeriods.TakeLast(MaxSelections).ToList();
                query.TimePeriod.StartYear = croppedTimePeriods.First().Year;
                query.TimePeriod.StartCode = croppedTimePeriods.First().TimeIdentifier;
                query.TimePeriod.EndYear = croppedTimePeriods.Last().Year;
                query.TimePeriod.EndCode = croppedTimePeriods.Last().TimeIdentifier;

                if (!await IsCroppingRequired(dataSet, query))
                {
                    return query;
                }
            }
        }

        return await CropLocations(dataSet, query, cancellationToken);
    }

    private static async Task<FullTableQuery> CropLocations(
        IStorageDataSet dataSet,
        FullTableQuery query,
        CancellationToken cancellationToken
    )
    {
        var maxLocationsPerGeographicLevel = new Dictionary<GeographicLevel, int>
        {
            { GeographicLevel.Country, 1 },
            { GeographicLevel.Region, 2 },
            { GeographicLevel.LocalAuthority, 2 },
            { GeographicLevel.EnglishDevolvedArea, 2 },
            { GeographicLevel.Institution, 2 },
            { GeographicLevel.MayoralCombinedAuthority, 2 },
            { GeographicLevel.LocalEnterprisePartnership, 2 },
            { GeographicLevel.LocalSkillsImprovementPlanArea, 2 },
            { GeographicLevel.LocalAuthorityDistrict, 2 },
            { GeographicLevel.MultiAcademyTrust, 2 },
            { GeographicLevel.OpportunityArea, 2 },
            { GeographicLevel.ParliamentaryConstituency, 2 },
            { GeographicLevel.PlanningArea, 2 },
            { GeographicLevel.PoliceForceArea, 2 },
            { GeographicLevel.Provider, 2 },
            { GeographicLevel.RscRegion, 2 },
            { GeographicLevel.School, 2 },
            { GeographicLevel.Sponsor, 2 },
            { GeographicLevel.Ward, 2 },
            { GeographicLevel.Campus, 2 },
        };

        var locations = await dataSet.ListLocations(query.LocationIds, cancellationToken);

        var croppedLocationIds = locations
            .GroupBy(l => l.GeographicLevel)
            .SelectMany(g => g.OrderBy(l => l.Id).Take(maxLocationsPerGeographicLevel[g.Key]).Select(l => l.Id))
            .Take(MaxSelections)
            .ToList();

        query.LocationIds = croppedLocationIds;

        return query;
    }
}
