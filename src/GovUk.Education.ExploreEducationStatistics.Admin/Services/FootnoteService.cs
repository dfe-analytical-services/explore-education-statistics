#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels.Statistics;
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
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;
using RolloverReviewItemType = GovUk.Education.ExploreEducationStatistics.Content.Model.RolloverReviewItemType;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class FootnoteService(
    StatisticsDbContext context,
    IPersistenceHelper<ContentDbContext> contentPersistenceHelper,
    IUserService userService,
    IDataBlockService dataBlockService,
    IFootnoteRepository footnoteRepository,
    IReleaseSubjectRepository releaseSubjectRepository,
    IPersistenceHelper<StatisticsDbContext> statisticsPersistenceHelper,
    IStorageDataSetResolver storageDataSetResolver,
    IRolloverReviewService rolloverReviewService,
    IRolloverDependentsService rolloverDependentsService
) : IFootnoteService
{
    public async Task<Either<ActionResult, FootnoteViewModel>> CreateFootnote(
        Guid releaseVersionId,
        string content,
        IReadOnlySet<Guid> filterIds,
        IReadOnlySet<Guid> filterGroupIds,
        IReadOnlySet<Guid> filterItemIds,
        IReadOnlySet<Guid> indicatorIds,
        IReadOnlySet<Guid> subjectIds
    )
    {
        return await contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanUpdateReleaseVersion)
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
                var currentMaxOrder = await context
                    .Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
                    .MaxAsync(footnote => (int?)footnote.Order);

                var order = currentMaxOrder.HasValue ? currentMaxOrder.Value + 1 : 0;

                var footnote = await footnoteRepository.CreateFootnote(
                    releaseVersionId,
                    content,
                    filterLinks: footnoteLinks.Filters,
                    filterGroupLinks: footnoteLinks.FilterGroups,
                    filterItemLinks: footnoteLinks.FilterItems,
                    indicatorLinks: footnoteLinks.Indicators,
                    subjectIds: subjectIds,
                    order
                );

                await dataBlockService.InvalidateCachedDataBlocks(releaseVersionId);
                return await GetFootnote(releaseVersionId, footnote.Id);
            });
    }

    public async Task<Either<ActionResult, Unit>> DeleteFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return await contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(_ =>
                statisticsPersistenceHelper.CheckEntityExists<Footnote>(
                    footnoteId,
                    query => query.Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
                )
            )
            .OnSuccessVoid(async footnote =>
            {
                await footnoteRepository.DeleteFootnote(releaseVersionId: releaseVersionId, footnoteId: footnote.Id);

                await rolloverReviewService.RemoveReviewItems(
                    releaseVersionId: releaseVersionId,
                    itemType: RolloverReviewItemType.Footnote,
                    itemIds: [footnote.Id]
                );

                await dataBlockService.InvalidateCachedDataBlocks(releaseVersionId);
            });
    }

    public async Task<Either<ActionResult, FootnoteViewModel>> UpdateFootnote(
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
        return await contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanUpdateReleaseVersion)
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
            .OnSuccessCombineWith(_ =>
                statisticsPersistenceHelper.CheckEntityExists<Footnote>(
                    footnoteId,
                    query => HydrateFootnote(query).Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
                )
            )
            .OnSuccess(async footnoteLinksAndFootnote =>
            {
                var (footnoteLinks, footnote) = footnoteLinksAndFootnote;

                context.Update(footnote);

                footnote.Content = content;

                footnote.Filters = footnoteLinks.Filters;
                footnote.FilterGroups = footnoteLinks.FilterGroups;
                footnote.FilterItems = footnoteLinks.FilterItems;
                footnote.Indicators = footnoteLinks.Indicators;
                footnote.Subjects = subjectIds
                    .Select(subjectId => new SubjectFootnote { SubjectId = subjectId })
                    .ToList();

                await context.SaveChangesAsync();
                var updatedFootnote = await footnoteRepository.GetFootnote(footnoteId);
                return BuildFootnoteViewModel(updatedFootnote);
            })
            .OnSuccessDo(async _ => await dataBlockService.InvalidateCachedDataBlocks(releaseVersionId));
    }

    public async Task<Either<ActionResult, Unit>> UpdateFootnotes(Guid releaseVersionId, FootnotesUpdateRequest request)
    {
        return await contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanUpdateReleaseVersion)
            .OnSuccess(() => ValidateFootnoteIdsForRelease(releaseVersionId, request.FootnoteIds))
            .OnSuccessVoid(async _ =>
            {
                // Set the order of each footnote based on the order observed in the request
                await request
                    .FootnoteIds.ToAsyncEnumerable()
                    .ForEachAwaitAsync(
                        async (footnoteId, index) =>
                        {
                            var footnote = await context.Footnote.SingleAsync(footnote => footnote.Id == footnoteId);
                            context.Update(footnote);
                            footnote.Order = index;
                        }
                    );
                await context.SaveChangesAsync();
            })
            .OnSuccessVoid(async _ => await dataBlockService.InvalidateCachedDataBlocks(releaseVersionId));
    }

    public Task<Either<ActionResult, FootnoteViewModel>> GetFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanViewReleaseVersion)
            .OnSuccess<ActionResult, ReleaseVersion, FootnoteViewModel>(async release =>
            {
                var footnote = await footnoteRepository.GetFootnote(footnoteId);

                if (footnote.ReleaseVersionId != release.Id)
                {
                    return new NotFoundResult();
                }

                return BuildFootnoteViewModel(footnote);
            });
    }

    public async Task<Either<ActionResult, List<FootnoteViewModel>>> GetFootnotes(Guid releaseVersionId)
    {
        return await contentPersistenceHelper
            .CheckEntityExists<ReleaseVersion>(releaseVersionId, query => query.Include(rv => rv.Release))
            .OnSuccess(userService.CheckCanViewReleaseVersion)
            .OnSuccess(async _ =>
            {
                var footnotes = await footnoteRepository.GetFootnotes(releaseVersionId);

                var rolloverStatuses = await rolloverDependentsService.GetStatuses(
                    releaseVersionId,
                    RolloverReviewItemType.Footnote
                );

                return footnotes
                    .Select(footnote =>
                        BuildFootnoteViewModel(footnote, rolloverStatuses.GetValueOrDefault(footnote.Id))
                    )
                    .ToList();
            });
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
        var allReleaseFootnoteIds = await context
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
        var releaseSubjects = await releaseSubjectRepository.FindAll(releaseVersionId);
        var releaseVersionSubjectIds = releaseSubjects.Select(rs => rs.SubjectId).ToList();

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

            var dataSet = await storageDataSetResolver.Resolve(subjectId);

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

    private static FootnoteViewModel BuildFootnoteViewModel(
        Footnote footnote,
        RolloverItemStatusViewModel? rolloverStatus = null
    )
    {
        var subjects = new Dictionary<Guid, FootnoteSubjectViewModel>();

        foreach (var subjectFootnote in footnote.Subjects)
        {
            GetOrAddSubject(subjects, subjectFootnote.SubjectId).Selected = true;
        }

        foreach (var filterFootnote in footnote.Filters)
        {
            GetOrAddFilter(subjects, filterFootnote.SubjectId, filterFootnote.FilterId).Selected = true;
        }

        foreach (var filterGroupFootnote in footnote.FilterGroups)
        {
            GetOrAddFilterGroup(
                subjects,
                filterGroupFootnote.SubjectId,
                filterGroupFootnote.FilterId,
                filterGroupFootnote.FilterGroupId
            ).Selected = true;
        }

        foreach (var filterItemFootnote in footnote.FilterItems)
        {
            GetOrAddFilterGroup(
                subjects,
                filterItemFootnote.SubjectId,
                filterItemFootnote.FilterId,
                filterItemFootnote.FilterGroupId
            )
                .FilterItems.Add(filterItemFootnote.FilterItemId.ToString());
        }

        foreach (var indicatorFootnote in footnote.Indicators)
        {
            GetOrAddSubject(subjects, indicatorFootnote.SubjectId)
                .IndicatorGroups.GetOrSet(
                    indicatorFootnote.IndicatorGroupId,
                    () => new FootnoteIndicatorGroupViewModel { Indicators = [] }
                )
                .Indicators.Add(indicatorFootnote.IndicatorId.ToString());
        }

        return new FootnoteViewModel
        {
            Id = footnote.Id,
            Content = footnote.Content,
            Subjects = subjects,
            RolloverStatus = rolloverStatus,
        };

        static FootnoteSubjectViewModel GetOrAddSubject(
            Dictionary<Guid, FootnoteSubjectViewModel> subjects,
            Guid subjectId
        ) => subjects.GetOrSet(subjectId, () => new FootnoteSubjectViewModel { Filters = [], IndicatorGroups = [] });

        static FootnoteFilterViewModel GetOrAddFilter(
            Dictionary<Guid, FootnoteSubjectViewModel> subjects,
            Guid subjectId,
            Guid filterId
        ) =>
            GetOrAddSubject(subjects, subjectId)
                .Filters.GetOrSet(filterId, () => new FootnoteFilterViewModel { FilterGroups = [] });

        static FootnoteFilterGroupViewModel GetOrAddFilterGroup(
            Dictionary<Guid, FootnoteSubjectViewModel> subjects,
            Guid subjectId,
            Guid filterId,
            Guid filterGroupId
        ) =>
            GetOrAddFilter(subjects, subjectId, filterId)
                .FilterGroups.GetOrSet(filterGroupId, () => new FootnoteFilterGroupViewModel { FilterItems = [] });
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
