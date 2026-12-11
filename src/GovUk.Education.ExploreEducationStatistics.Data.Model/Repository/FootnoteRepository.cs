#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GovUk.Education.ExploreEducationStatistics.Data.Model.Repository;

public class FootnoteRepository : IFootnoteRepository
{
    private readonly StatisticsDbContext _context;
    private readonly ILogger<FootnoteRepository> _logger;

    public FootnoteRepository(StatisticsDbContext context, ILogger<FootnoteRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Footnote> CreateFootnote( // @AIFix inline the one usage of this and remove it
        Guid releaseVersionId,
        string content,
        List<FilterFootnote> filterLinks,
        List<FilterGroupFootnote> filterGroupLinks,
        List<FilterItemFootnote> filterItemLinks,
        List<IndicatorFootnote> indicatorLinks,
        IReadOnlySet<Guid> subjectIds,
        int order
    )
    {
        var footnote = new Footnote
        {
            ReleaseVersionId = releaseVersionId,
            Content = content,
            Order = order,
            Filters = filterLinks,
            FilterGroups = filterGroupLinks,
            FilterItems = filterItemLinks,
            Indicators = indicatorLinks,
            Subjects = subjectIds.Select(subjectId => new SubjectFootnote { SubjectId = subjectId }).ToList(),
        };

        await _context.Footnote.AddAsync(footnote);
        await _context.SaveChangesAsync();

        return footnote;
    }

    public async Task<Dictionary<Guid, Guid>> CopyFootnotes(Guid sourceReleaseVersionId, Guid targetReleaseVersionId)
    {
        var sourceFootnotes = await GetFootnotes(sourceReleaseVersionId);

        var targetSubjectIds = await _context
            .ReleaseSubject.Where(rs => rs.ReleaseVersionId == targetReleaseVersionId)
            .Select(rs => rs.SubjectId)
            .ToHashSetAsync();

        var footnoteCopiesBySourceId = sourceFootnotes
            .ToDictionary(
                sourceFootnote => sourceFootnote.Id,
                sourceFootnote => new Footnote
                {
                    ReleaseVersionId = targetReleaseVersionId,
                    Content = sourceFootnote.Content,
                    Order = sourceFootnote.Order,
                    Filters = sourceFootnote
                        .Filters.Where(filterFootnote => targetSubjectIds.Contains(filterFootnote.SubjectId))
                        .Select(filterFootnote => new FilterFootnote
                        {
                            FilterId = filterFootnote.FilterId,
                            SubjectId = filterFootnote.SubjectId,
                        })
                        .ToList(),
                    FilterGroups = sourceFootnote
                        .FilterGroups.Where(filterGroupFootnote =>
                            targetSubjectIds.Contains(filterGroupFootnote.SubjectId)
                        )
                        .Select(filterGroupFootnote => new FilterGroupFootnote
                        {
                            FilterGroupId = filterGroupFootnote.FilterGroupId,
                            FilterId = filterGroupFootnote.FilterId,
                            SubjectId = filterGroupFootnote.SubjectId,
                        })
                        .ToList(),
                    FilterItems = sourceFootnote
                        .FilterItems.Where(filterItemFootnote =>
                            targetSubjectIds.Contains(filterItemFootnote.SubjectId)
                        )
                        .Select(filterItemFootnote => new FilterItemFootnote
                        {
                            FilterItemId = filterItemFootnote.FilterItemId,
                            FilterGroupId = filterItemFootnote.FilterGroupId,
                            FilterId = filterItemFootnote.FilterId,
                            SubjectId = filterItemFootnote.SubjectId,
                        })
                        .ToList(),
                    Indicators = sourceFootnote
                        .Indicators.Where(indicatorFootnote => targetSubjectIds.Contains(indicatorFootnote.SubjectId))
                        .Select(indicatorFootnote => new IndicatorFootnote
                        {
                            IndicatorId = indicatorFootnote.IndicatorId,
                            IndicatorGroupId = indicatorFootnote.IndicatorGroupId,
                            SubjectId = indicatorFootnote.SubjectId,
                        })
                        .ToList(),
                    Subjects = sourceFootnote
                        .Subjects.Where(subjectFootnote => targetSubjectIds.Contains(subjectFootnote.SubjectId))
                        .Select(subjectFootnote => new SubjectFootnote { SubjectId = subjectFootnote.SubjectId })
                        .ToList(),
                }
            )
            .Where(entry =>
                entry.Value.Filters.Count > 0
                || entry.Value.FilterGroups.Count > 0
                || entry.Value.FilterItems.Count > 0
                || entry.Value.Indicators.Count > 0
                || entry.Value.Subjects.Count > 0
            )
            .ToDictionary();

        await _context.Footnote.AddRangeAsync(footnoteCopiesBySourceId.Values);
        await _context.SaveChangesAsync();

        return footnoteCopiesBySourceId.ToDictionary(entry => entry.Key, entry => entry.Value.Id);
    }

    public async Task<List<Footnote>> GetFootnotesForSelection(
        Guid releaseVersionId,
        Guid subjectId,
        IList<FilterItem> filterItems,
        IReadOnlyCollection<Guid> indicatorIds
    )
    {
        var filterItemIds = filterItems.Select(filterItem => filterItem.Id).ToList();
        var filterGroupIds = filterItems.Select(filterItem => filterItem.FilterGroupId).Distinct().ToList();
        var filterIds = filterItems.Select(filterItem => filterItem.FilterGroup.FilterId).Distinct().ToList();

        var footnotesQueryable = _context.Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId);

        // If the list of filter and indicator id's are empty,
        // return early with only footnotes that apply directly to this subject
        if (filterItemIds.Count == 0 && indicatorIds.Count == 0)
        {
            return await footnotesQueryable
                .Where(footnote =>
                    footnote.Subjects.Any(subjectFootnote => subjectFootnote.SubjectId == subjectId)
                    // We don't allow a footnote to apply to directly to a subject and to specific subject data
                    // of the same subject at the same time, so these additional conditions aren't strictly necessary
                    && footnote.FilterItems.All(itemFootnote => itemFootnote.SubjectId != subjectId)
                    && footnote.FilterGroups.All(filterGroupFootnote => filterGroupFootnote.SubjectId != subjectId)
                    && footnote.Filters.All(filterFootnote => filterFootnote.SubjectId != subjectId)
                    && footnote.Indicators.All(indicatorFootnote => indicatorFootnote.SubjectId != subjectId)
                )
                .OrderBy(footnote => footnote.Order)
                .ThenBy(footnote => footnote.Id)
                .ToListAsync();
        }

        footnotesQueryable = footnotesQueryable.Where(footnote =>
            // A footnote must be applied directly to this subject id
            footnote.Subjects.Any(subjectFootnote => subjectFootnote.SubjectId == subjectId)
            ||
            // or be applicable to it through filters / filter groups / filter items or indicators.
            (
                // It must be applicable to it in some way
                // rather than just being applicable exclusively to other subjects
                (
                    footnote.FilterItems.Any(filterItemFootnote => filterItemFootnote.SubjectId == subjectId)
                    || footnote.FilterGroups.Any(filterGroupFootnote => filterGroupFootnote.SubjectId == subjectId)
                    || footnote.Filters.Any(filterFootnote => filterFootnote.SubjectId == subjectId)
                    || footnote.Indicators.Any(indicatorFootnote => indicatorFootnote.SubjectId == subjectId)
                )
                &&
                // and it must be applicable to one or more filters / filter groups / filter items if there are any.
                (
                    // It's either not got any applicable filters / filter groups / filter items for this subject id
                    (
                        footnote.FilterItems.All(filterItemFootnote => filterItemFootnote.SubjectId != subjectId)
                        && footnote.FilterGroups.All(filterGroupFootnote => filterGroupFootnote.SubjectId != subjectId)
                        && footnote.Filters.All(filterFootnote => filterFootnote.SubjectId != subjectId)
                    )
                    ||
                    // or it's got a filter item for this subject id applicable to one of the filter item id's
                    footnote.FilterItems.Any(filterItemFootnote =>
                        filterItemFootnote.SubjectId == subjectId
                        && filterItemIds.Contains(filterItemFootnote.FilterItemId)
                    )
                    ||
                    // or it's got a filter group for this subject id applicable to one of the filter group id's
                    footnote.FilterGroups.Any(filterGroupFootnote =>
                        filterGroupFootnote.SubjectId == subjectId
                        && filterGroupIds.Contains(filterGroupFootnote.FilterGroupId)
                    )
                    ||
                    // or it's got a filter for this subject id applicable to one of the filter id's.
                    footnote.Filters.Any(filterFootnote =>
                        filterFootnote.SubjectId == subjectId && filterIds.Contains(filterFootnote.FilterId)
                    )
                )
                &&
                // and it must be applicable to one or more of the indicators if there are any.
                (
                    // It's either not got any applicable indicators for this subject id
                    footnote.Indicators.All(indicatorFootnote => indicatorFootnote.SubjectId != subjectId)
                    ||
                    // or it's got an indicator for this subject id applicable to one of the indicator id's.
                    footnote.Indicators.Any(indicatorFootnote =>
                        indicatorFootnote.SubjectId == subjectId && indicatorIds.Contains(indicatorFootnote.IndicatorId)
                    )
                )
            )
        );

        // Execute the query
        return await footnotesQueryable
            .OrderBy(footnote => footnote.Order)
            .ThenBy(footnote => footnote.Id)
            .ToListAsync();
    }

    public async Task DeleteFootnotesBySubject(Guid releaseVersionId, Guid subjectId)
    {
        var footnotes = await GetFootnotes(releaseVersionId, subjectId);

        await footnotes
            .ToAsyncEnumerable()
            .ForEachAwaitAsync(async footnote => // @AIFix turn into a foreach loop
            {
                if (
                    await IsFootnoteLinkedToAnotherSubjectForThisRelease(
                        footnoteId: footnote.Id,
                        releaseVersionId: releaseVersionId,
                        subjectId: subjectId
                    )
                )
                {
                    // Don't delete the footnote because it's linked to other subjects of this release version

                    var filterItemFootnoteLinks = _context.FilterItemFootnote.Where(filterItemFootnote =>
                        filterItemFootnote.FootnoteId == footnote.Id && filterItemFootnote.SubjectId == subjectId
                    );
                    _context.FilterItemFootnote.RemoveRange(filterItemFootnoteLinks);

                    var filterGroupFootnoteLinks = _context.FilterGroupFootnote.Where(filterGroupFootnote =>
                        filterGroupFootnote.FootnoteId == footnote.Id && filterGroupFootnote.SubjectId == subjectId
                    );
                    _context.FilterGroupFootnote.RemoveRange(filterGroupFootnoteLinks);

                    var filterFootnoteLinks = _context.FilterFootnote.Where(filterFootnote =>
                        filterFootnote.FootnoteId == footnote.Id && filterFootnote.SubjectId == subjectId
                    );
                    _context.FilterFootnote.RemoveRange(filterFootnoteLinks);

                    var indicatorFootnoteLinks = _context.IndicatorFootnote.Where(indicatorFootnote =>
                        indicatorFootnote.FootnoteId == footnote.Id && indicatorFootnote.SubjectId == subjectId
                    );
                    _context.IndicatorFootnote.RemoveRange(indicatorFootnoteLinks);

                    var subjectFootnoteLinks = _context.SubjectFootnote.Where(subjectFootnote =>
                        subjectFootnote.FootnoteId == footnote.Id && subjectFootnote.SubjectId == subjectId
                    );
                    _context.SubjectFootnote.RemoveRange(subjectFootnoteLinks);

                    await _context.SaveChangesAsync();
                }
                else
                {
                    // It's safe to delete the footnote as it's not linked to any other subject of this release version
                    await DeleteFootnote(releaseVersionId: releaseVersionId, footnoteId: footnote.Id);
                }
            });
    }

    public async Task DeleteFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        var footnoteToRemove = await GetBaseFootnoteQuery()
            // Base includes only needed for tests, due to cascade deletes removing all footnote links
            .SingleAsync(f => f.Id == footnoteId && f.ReleaseVersionId == releaseVersionId);

        var footnotesToReorder = await _context
            .Footnote.Where(f => f.ReleaseVersionId == releaseVersionId && f.Order > footnoteToRemove.Order)
            .OrderBy(f => f.Order)
            .ToListAsync();

        _context.Footnote.Remove(footnoteToRemove);
        _context.Footnote.UpdateRange(footnotesToReorder);
        footnotesToReorder.ForEach(footnoteToReorder => // @MarkFix think this can be simplified? Just do it all in the _context.Footnote LINQ above with a ForEach?
        {
            if (footnoteToReorder.Order > 0)
            {
                footnoteToReorder.Order--;
            }
        });
        await _context.SaveChangesAsync();
    }

    public Task<Footnote> GetFootnote(Guid id)
    {
        return GetBaseFootnoteQuery().SingleAsync(f => f.Id == id);
    }

    public async Task<Footnote?> GetFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        var subjectsIdsForReleaseVersion = await _context
            .ReleaseSubject.Where(rs => rs.ReleaseVersionId == releaseVersionId)
            .Select(rs => rs.SubjectId)
            .ToListAsync();

        var footnotes = await GetFootnotes(
            _context.Footnote.Where(footnote =>
                footnote.Id == footnoteId && footnote.ReleaseVersionId == releaseVersionId
            ),
            subjectsIdsForReleaseVersion
        );

        return footnotes.SingleOrDefault();
    }

    public async Task<List<Footnote>> GetFootnotes(Guid releaseVersionId, Guid? subjectId = null)
    {
        if (subjectId.HasValue)
        {
            return await GetFootnotes(
                _context.Footnote.Where(footnote =>
                    footnote.ReleaseVersionId == releaseVersionId
                    && (
                        footnote.Subjects.Any(link => link.SubjectId == subjectId)
                        || footnote.Filters.Any(link => link.SubjectId == subjectId)
                        || footnote.FilterGroups.Any(link => link.SubjectId == subjectId)
                        || footnote.FilterItems.Any(link => link.SubjectId == subjectId)
                        || footnote.Indicators.Any(link => link.SubjectId == subjectId)
                    )
                ),
                new List<Guid> { subjectId.Value }
            );
        }

        var subjectsIdsForReleaseVersion = await _context
            .ReleaseSubject.Where(rs => rs.ReleaseVersionId == releaseVersionId)
            .Select(rs => rs.SubjectId)
            .ToListAsync();

        var footnoteIdsWithInvalidLinks = await _context
            .Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId)
            .Where(footnote =>
                (
                    !footnote.Subjects.Any()
                    && !footnote.Filters.Any()
                    && !footnote.FilterGroups.Any()
                    && !footnote.FilterItems.Any()
                    && !footnote.Indicators.Any()
                )
                || footnote.Subjects.Any(link => !subjectsIdsForReleaseVersion.Contains(link.SubjectId))
                || footnote.Filters.Any(link => !subjectsIdsForReleaseVersion.Contains(link.SubjectId))
                || footnote.FilterGroups.Any(link => !subjectsIdsForReleaseVersion.Contains(link.SubjectId))
                || footnote.FilterItems.Any(link => !subjectsIdsForReleaseVersion.Contains(link.SubjectId))
                || footnote.Indicators.Any(link => !subjectsIdsForReleaseVersion.Contains(link.SubjectId))
            )
            .Select(footnote => footnote.Id)
            .ToListAsync();

        if (footnoteIdsWithInvalidLinks.Count > 0)
        {
            _logger.LogError(
                "ReleaseVersion {ReleaseVersionId} has footnotes with no links, or with links to subjects that aren't attached to it. FootnoteIds: [{FootnoteIds}]",
                releaseVersionId,
                footnoteIdsWithInvalidLinks.JoinToString(", ")
            );
        }

        return await GetFootnotes(
            _context.Footnote.Where(footnote => footnote.ReleaseVersionId == releaseVersionId),
            subjectsIdsForReleaseVersion
        );
    }

    private static async Task<List<Footnote>> GetFootnotes(IQueryable<Footnote> footnotes, List<Guid> subjectIds)
    {
        return (
            await footnotes
                .Select(f => new Footnote
                {
                    Id = f.Id,
                    Content = f.Content,
                    Order = f.Order,
                    ReleaseVersionId = f.ReleaseVersionId,
                    Filters = f.Filters.Where(filterFootnote => subjectIds.Contains(filterFootnote.SubjectId)).ToList(),
                    Indicators = f
                        .Indicators.Where(indicatorFootnote => subjectIds.Contains(indicatorFootnote.SubjectId))
                        .ToList(),
                    FilterGroups = f
                        .FilterGroups.Where(filterGroupFootnote => subjectIds.Contains(filterGroupFootnote.SubjectId))
                        .ToList(),
                    FilterItems = f
                        .FilterItems.Where(filterItemFootnote => subjectIds.Contains(filterItemFootnote.SubjectId))
                        .ToList(),
                    Subjects = f
                        .Subjects.Where(subjectFootnote => subjectIds.Contains(subjectFootnote.SubjectId))
                        .ToList(),
                })
                .ToListAsync()
        )
            .OrderBy(f => f.Order)
            .ThenBy(f => f.Id)
            .ToList();
    }

    private IQueryable<Footnote> GetBaseFootnoteQuery()
    {
        return _context
            .Footnote.Include(footnote => footnote.Filters)
            .Include(footnote => footnote.FilterGroups)
            .Include(footnote => footnote.FilterItems)
            .Include(footnote => footnote.Indicators)
            .Include(footnote => footnote.Subjects);
    }

    public async Task<IList<Subject>> GetSubjectsWithNoFootnotes(Guid releaseVersionId)
    {
        return await _context
            .ReleaseSubject.Where(releaseSubject => releaseSubject.ReleaseVersionId == releaseVersionId)
            .Where(releaseSubject =>
                !releaseSubject.Subject.Footnotes.Any()
                && !_context.FilterFootnote.Any(filterFootnote => filterFootnote.SubjectId == releaseSubject.SubjectId)
                && !_context.FilterGroupFootnote.Any(filterGroupFootnote =>
                    filterGroupFootnote.SubjectId == releaseSubject.SubjectId
                )
                && !_context.FilterItemFootnote.Any(filterItemFootnote =>
                    filterItemFootnote.SubjectId == releaseSubject.SubjectId
                )
                && !_context.IndicatorFootnote.Any(indicatorFootnote =>
                    indicatorFootnote.SubjectId == releaseSubject.SubjectId
                )
            )
            .Select(releaseSubject => releaseSubject.Subject)
            .ToListAsync();
    }

    private async Task<bool> IsFootnoteLinkedToAnotherSubjectForThisRelease(
        Guid footnoteId,
        Guid releaseVersionId,
        Guid subjectId
    )
    {
        var otherSubjectIds = await _context
            .ReleaseSubject.Where(rs => rs.ReleaseVersionId == releaseVersionId && rs.SubjectId != subjectId)
            .Select(rs => rs.SubjectId)
            .ToListAsync();

        var footnote = await GetFootnote(footnoteId);
        return footnote.Subjects.Any(subject => otherSubjectIds.Contains(subject.SubjectId))
            || footnote.Filters.Any(filter => otherSubjectIds.Contains(filter.SubjectId))
            || footnote.Indicators.Any(indicator => otherSubjectIds.Contains(indicator.SubjectId))
            || footnote.FilterGroups.Any(filterGroup => otherSubjectIds.Contains(filterGroup.SubjectId))
            || footnote.FilterItems.Any(filterItem => otherSubjectIds.Contains(filterItem.SubjectId));
    }
}
