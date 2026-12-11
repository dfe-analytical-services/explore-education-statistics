#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Common.Utils.ComparerUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Validators.ValidationUtils;
using DataImportStatus = GovUk.Education.ExploreEducationStatistics.Content.Model.DataImportStatus;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;
using RolloverReviewItemType = GovUk.Education.ExploreEducationStatistics.Content.Model.RolloverReviewItemType;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class FootnoteService : IFootnoteService
{
    private readonly StatisticsDbContext _statisticsDbContext;
    private readonly ContentDbContext _contentDbContext;
    private readonly IPersistenceHelper<ContentDbContext> _contentPersistenceHelper;
    private readonly IUserService _userService;
    private readonly IDataBlockService _dataBlockService;
    private readonly IFootnoteRepository _footnoteRepository;
    private readonly IStorageDataSetResolver _storageDataSetResolver;
    private readonly IRolloverReviewService _rolloverReviewService;

    public FootnoteService(
        StatisticsDbContext statisticsDbContext,
        ContentDbContext contentDbContext,
        IPersistenceHelper<ContentDbContext> contentPersistenceHelper,
        IUserService userService,
        IDataBlockService dataBlockService,
        IFootnoteRepository footnoteRepository,
        IStorageDataSetResolver storageDataSetResolver,
        IRolloverReviewService rolloverReviewService
    )
    {
        _statisticsDbContext = statisticsDbContext;
        _contentDbContext = contentDbContext;
        _contentPersistenceHelper = contentPersistenceHelper;
        _userService = userService;
        _dataBlockService = dataBlockService;
        _footnoteRepository = footnoteRepository;
        _storageDataSetResolver = storageDataSetResolver;
        _rolloverReviewService = rolloverReviewService;
    }

    public async Task<Either<ActionResult, Footnote>> CreateFootnote(
        Guid releaseVersionId,
        string content,
        IReadOnlySet<Guid> filterIds,
        IReadOnlySet<Guid> filterGroupIds,
        IReadOnlySet<Guid> filterItemIds,
        IReadOnlySet<Guid> indicatorIds,
        IReadOnlySet<Guid> subjectIds
    )
    {
        return await _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(_ =>
                CreateFootnoteLinks(
                    releaseVersionId,
                    subjectIds,
                    filterIds,
                    filterGroupIds,
                    filterItemIds,
                    indicatorIds
                )
            )
            .OnSuccess(async footnoteLinks =>
            {
                var currentMaxOrder = await _statisticsDbContext
                    .Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
                    .MaxAsync(footnote => (int?)footnote.Order);

                var order = currentMaxOrder.HasValue ? currentMaxOrder.Value + 1 : 0;

                var footnote = await _footnoteRepository.CreateFootnote(
                    releaseVersionId,
                    content,
                    filterLinks: footnoteLinks.Filters,
                    filterGroupLinks: footnoteLinks.FilterGroups,
                    filterItemLinks: footnoteLinks.FilterItems,
                    indicatorLinks: footnoteLinks.Indicators,
                    subjectIds: subjectIds,
                    order
                );

                await _dataBlockService.InvalidateCachedDataBlocks(releaseVersionId);
                return await GetFootnote(releaseVersionId, footnote.Id);
            });
    }

    public async Task<Either<ActionResult, Unit>> DeleteFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return await _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(_ =>
                _statisticsDbContext.Footnote.SingleOrNotFoundAsync(footnote =>
                    footnote.Id == footnoteId && footnote.ReleaseVersionId == releaseVersionId
                )
            )
            .OnSuccessVoid(async footnote =>
            {
                await _footnoteRepository.DeleteFootnote(releaseVersionId: releaseVersionId, footnoteId: footnote.Id);

                await _rolloverReviewService.RemoveReviewItems(
                    releaseVersionId: releaseVersionId,
                    itemType: RolloverReviewItemType.Footnote,
                    itemIds: [footnote.Id]
                );

                await _dataBlockService.InvalidateCachedDataBlocks(releaseVersionId);
            });
    }

    public async Task<Either<ActionResult, Footnote>> UpdateFootnote(
        Guid releaseVersionId,
        Guid footnoteId,
        string content,
        IReadOnlySet<Guid> filterIds,
        IReadOnlySet<Guid> filterGroupIds,
        IReadOnlySet<Guid> filterItemIds,
        IReadOnlySet<Guid> indicatorIds,
        IReadOnlySet<Guid> subjectIds
    )
    {
        return await _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(_ =>
                HydrateFootnote(_statisticsDbContext.Footnote)
                    .SingleOrNotFoundAsync(footnote =>
                        footnote.Id == footnoteId && footnote.ReleaseVersionId == releaseVersionId
                    )
            )
            .OnSuccessCombineWith(_ =>
                CreateFootnoteLinks(
                    releaseVersionId,
                    subjectIds,
                    filterIds,
                    filterGroupIds,
                    filterItemIds,
                    indicatorIds
                )
            )
            .OnSuccess(async footnoteAndFootnoteLinks =>
            {
                var (footnote, footnoteLinks) = footnoteAndFootnoteLinks;

                _statisticsDbContext.Update(footnote);

                footnote.Content = content;

                footnote.Filters = footnoteLinks.Filters;
                footnote.FilterGroups = footnoteLinks.FilterGroups;
                footnote.FilterItems = footnoteLinks.FilterItems;
                footnote.Indicators = footnoteLinks.Indicators;
                footnote.Subjects = subjectIds
                    .Select(subjectId => new SubjectFootnote { SubjectId = subjectId })
                    .ToList();

                await _statisticsDbContext.SaveChangesAsync();
                return await _footnoteRepository.GetFootnote(footnoteId);
            })
            .OnSuccessDo(async _ => await _dataBlockService.InvalidateCachedDataBlocks(releaseVersionId));
    }

    public async Task<Either<ActionResult, Unit>> UpdateFootnotes(Guid releaseVersionId, FootnotesUpdateRequest request)
    {
        return await _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(() => ValidateFootnoteIdsForRelease(releaseVersionId, request.FootnoteIds))
            .OnSuccessVoid(async _ =>
            {
                // Set the order of each footnote based on the order observed in the request
                await request
                    .FootnoteIds.ToAsyncEnumerable()
                    .ForEachAwaitAsync(
                        async (footnoteId, index) =>
                        {
                            var footnote = await _statisticsDbContext.Footnote.SingleAsync(footnote =>
                                footnote.Id == footnoteId
                            );
                            _statisticsDbContext.Update(footnote);
                            footnote.Order = index;
                        }
                    );
                await _statisticsDbContext.SaveChangesAsync();
            })
            .OnSuccessVoid(async _ => await _dataBlockService.InvalidateCachedDataBlocks(releaseVersionId));
    }

    public Task<Either<ActionResult, Footnote>> GetFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanViewReleaseVersion)
            .OnSuccess<ActionResult, ReleaseVersion, Footnote>(async release =>
            {
                var footnote = await _footnoteRepository.GetFootnote(footnoteId);

                if (footnote.ReleaseVersionId != release.Id)
                {
                    return new NotFoundResult();
                }

                return footnote;
            });
    }

    public async Task<Either<ActionResult, List<Footnote>>> GetFootnotes(Guid releaseVersionId)
    {
        return await _contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(_userService.CheckCanViewReleaseVersion)
            .OnSuccess(async _ => await _footnoteRepository.GetFootnotes(releaseVersionId));
    }

    private static IQueryable<Footnote> HydrateFootnote(IQueryable<Footnote> query)
    {
        return query
            .Include(f => f.Filters)
            .Include(f => f.FilterGroups)
            .Include(f => f.FilterItems)
            .Include(f => f.Indicators)
            .Include(f => f.Subjects);
    }

    private async Task<Either<ActionResult, Unit>> ValidateFootnoteIdsForRelease(
        Guid releaseVersionId,
        IEnumerable<Guid> footnoteIds
    )
    {
        var allReleaseFootnoteIds = await _statisticsDbContext
            .Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
            .Select(footnote => footnote.Id)
            .ToListAsync();

        if (!SequencesAreEqualIgnoringOrder(allReleaseFootnoteIds, footnoteIds))
        {
            return ValidationResult(ValidationErrorMessages.FootnotesDifferFromReleaseFootnotes);
        }

        return Unit.Instance;
    }

    private async Task<Either<ActionResult, FootnoteLinks>> CreateFootnoteLinks(
        Guid releaseVersionId,
        IReadOnlySet<Guid> subjectIds,
        IReadOnlySet<Guid> filterIds,
        IReadOnlySet<Guid> filterGroupIds,
        IReadOnlySet<Guid> filterItemIds,
        IReadOnlySet<Guid> indicatorIds
    )
    {
        if (
            subjectIds.Count == 0
            && filterIds.Count == 0
            && filterGroupIds.Count == 0
            && filterItemIds.Count == 0
            && indicatorIds.Count == 0
        )
        {
            return ValidationResult(ValidationMessages.GenerateErrorFootnoteMustHaveSubjectsFiltersOrIndicators());
        }

        var releaseVersionSubjectIds = await _contentDbContext
            .ReleaseFiles.Where(rf =>
                rf.ReleaseVersionId == releaseVersionId
                && rf.File.Type == FileType.Data
                && rf.File.ReplacingId == null
                && rf.File.SubjectId.HasValue
            )
            .Where(rf =>
                _contentDbContext.DataImports.Any(di =>
                    di.FileId == rf.FileId && di.Status == DataImportStatus.COMPLETE
                )
            )
            .Select(rf => rf.File.SubjectId!.Value)
            .ToListAsync();

        var unlinkedSubjectIds = subjectIds.Except(releaseVersionSubjectIds).ToList();
        if (unlinkedSubjectIds.Count > 0)
        {
            return ValidationResult(
                ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(
                    releaseVersionId,
                    unlinkedSubjectIds
                )
            );
        }

        var footnoteLinks = new FootnoteLinks(Filters: [], FilterGroups: [], FilterItems: [], Indicators: []);

        // We look for these specified ids in the release's datasets, stopping when all have been found
        var unlinkedFilterIds = filterIds.ToHashSet();
        var unlinkedFilterGroupIds = filterGroupIds.ToHashSet();
        var unlinkedFilterItemIds = filterItemIds.ToHashSet();
        var unlinkedIndicatorIds = indicatorIds.ToHashSet();

        foreach (var subjectId in releaseVersionSubjectIds)
        {
            if (AllLinked())
            {
                break;
            }

            var dataSet = await _storageDataSetResolver.Resolve(subjectId);

            var filterGroupsOrItemsUnlinked = unlinkedFilterGroupIds.Count > 0 || unlinkedFilterItemIds.Count > 0;

            if (unlinkedFilterIds.Count > 0 || filterGroupsOrItemsUnlinked)
            {
                var filters = await dataSet.ListFilters(includeItems: filterGroupsOrItemsUnlinked);
                LinkFilters(subjectId, filters);
            }

            if (unlinkedIndicatorIds.Count > 0)
            {
                var indicatorGroups = await dataSet.ListIndicatorGroups();
                LinkIndicators(subjectId, indicatorGroups);
            }
        }

        if (!AllLinked())
        {
            return ValidationResult(
                ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                    releaseVersionId,
                    unlinkedFilterIds,
                    unlinkedFilterGroupIds,
                    unlinkedFilterItemIds,
                    unlinkedIndicatorIds
                )
            );
        }

        return footnoteLinks;

        bool AllLinked() =>
            unlinkedFilterIds.Count == 0
            && unlinkedFilterGroupIds.Count == 0
            && unlinkedFilterItemIds.Count == 0
            && unlinkedIndicatorIds.Count == 0;

        void LinkFilters(Guid subjectId, List<Filter> filters)
        {
            var filterGroups = filters.SelectMany(filter => filter.FilterGroups).ToList();

            foreach (var filter in filters)
            {
                if (unlinkedFilterIds.Remove(filter.Id))
                {
                    footnoteLinks.Filters.Add(new FilterFootnote { FilterId = filter.Id, SubjectId = subjectId });
                }
            }

            foreach (var filterGroup in filterGroups)
            {
                if (unlinkedFilterGroupIds.Remove(filterGroup.Id))
                {
                    footnoteLinks.FilterGroups.Add(
                        new FilterGroupFootnote
                        {
                            FilterGroupId = filterGroup.Id,
                            FilterId = filterGroup.FilterId,
                            SubjectId = subjectId,
                        }
                    );
                }
            }

            var filterItems = filterGroups.SelectMany(
                filterGroup => filterGroup.FilterItems,
                (filterGroup, filterItem) => (FilterGroup: filterGroup, FilterItem: filterItem)
            );

            foreach (var (filterGroup, filterItem) in filterItems)
            {
                if (unlinkedFilterItemIds.Remove(filterItem.Id))
                {
                    footnoteLinks.FilterItems.Add(
                        new FilterItemFootnote
                        {
                            FilterItemId = filterItem.Id,
                            FilterGroupId = filterGroup.Id,
                            FilterId = filterGroup.FilterId,
                            SubjectId = subjectId,
                        }
                    );
                }
            }
        }

        void LinkIndicators(Guid subjectId, List<IndicatorGroup> indicatorGroups)
        {
            var indicators = indicatorGroups.SelectMany(
                indicatorGroup => indicatorGroup.Indicators,
                (indicatorGroup, indicator) => (IndicatorGroup: indicatorGroup, Indicator: indicator)
            );

            foreach (var (indicatorGroup, indicator) in indicators)
            {
                if (unlinkedIndicatorIds.Remove(indicator.Id))
                {
                    footnoteLinks.Indicators.Add(
                        new IndicatorFootnote
                        {
                            IndicatorId = indicator.Id,
                            IndicatorGroupId = indicatorGroup.Id,
                            SubjectId = subjectId,
                        }
                    );
                }
            }
        }
    }

    /// <summary>
    /// The links from a footnote to each filter, filter group, filter item and indicator it applies to.
    /// </summary>
    private record FootnoteLinks(
        List<FilterFootnote> Filters,
        List<FilterGroupFootnote> FilterGroups,
        List<FilterItemFootnote> FilterItems,
        List<IndicatorFootnote> Indicators
    );
}
