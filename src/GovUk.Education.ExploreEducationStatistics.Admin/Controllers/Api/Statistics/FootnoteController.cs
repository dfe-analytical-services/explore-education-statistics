using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels.Statistics;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Services;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.ViewModels.Meta;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IFootnoteService = GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.IFootnoteService;
using IReleaseService = GovUk.Education.ExploreEducationStatistics.Data.Services.Interfaces.IReleaseService;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Controllers.Api.Statistics;

[Route("api")]
[ApiController]
[Authorize]
public class FootnoteController(
    IFootnoteService footnoteService,
    IStorageDataSetResolver storageDataSetResolver,
    IReleaseService releaseService,
    IReleaseDataFileRepository releaseDataFileRepository
) : ControllerBase
{
    private static IComparer<string> LabelComparer { get; } = new LabelRelationalComparer();

    [HttpPost("releases/{releaseVersionId:guid}/footnotes")]
    public async Task<ActionResult<FootnoteViewModel>> CreateFootnote(
        Guid releaseVersionId,
        FootnoteCreateRequest footnote
    )
    {
        return await footnoteService
            .CreateFootnote(
                releaseVersionId,
                footnote.Content,
                footnote.Filters,
                footnote.FilterGroups,
                footnote.FilterItems,
                footnote.Indicators,
                footnote.Subjects
            )
            .HandleFailuresOrOk();
    }

    [HttpDelete("releases/{releaseVersionId:guid}/footnotes/{footnoteId:guid}")]
    public async Task<ActionResult> DeleteFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return await footnoteService
            .DeleteFootnote(releaseVersionId: releaseVersionId, footnoteId: footnoteId)
            .HandleFailuresOrNoContent();
    }

    [HttpGet("releases/{releaseVersionId:guid}/footnotes/{footnoteId:guid}")]
    public async Task<ActionResult<FootnoteViewModel>> GetFootnote(Guid releaseVersionId, Guid footnoteId)
    {
        return await footnoteService
            .GetFootnote(releaseVersionId: releaseVersionId, footnoteId: footnoteId)
            .HandleFailuresOrOk();
    }

    [HttpGet("releases/{releaseVersionId:guid}/footnotes")]
    public async Task<ActionResult<List<FootnoteViewModel>>> GetFootnotes(Guid releaseVersionId)
    {
        return await footnoteService.GetFootnotes(releaseVersionId).HandleFailuresOrOk();
    }

    [HttpPut("releases/{releaseVersionId:guid}/footnotes/{footnoteId:guid}")]
    public async Task<ActionResult<FootnoteViewModel>> UpdateFootnote(
        Guid releaseVersionId,
        Guid footnoteId,
        FootnoteUpdateRequest footnote
    )
    {
        return await footnoteService
            .UpdateFootnote(
                releaseVersionId: releaseVersionId,
                footnoteId: footnoteId,
                footnote.Content,
                filterIds: footnote.Filters,
                filterGroupIds: footnote.FilterGroups,
                filterItemIds: footnote.FilterItems,
                indicatorIds: footnote.Indicators,
                subjectIds: footnote.Subjects
            )
            .HandleFailuresOrOk();
    }

    [HttpGet("releases/{releaseVersionId:guid}/footnotes-meta")]
    public async Task<ActionResult<FootnotesMetaViewModel>> GetFootnotesMeta(Guid releaseVersionId)
    {
        return await releaseService
            .ListSubjects(releaseVersionId)
            .OnSuccess(async subjects =>
            {
                var subjectMetaViewModels = await subjects
                    .ToAsyncEnumerable()
                    .SelectAwait(async subject =>
                    {
                        var releaseFile = await releaseDataFileRepository.GetBySubject(releaseVersionId, subject.Id);
                        var dataSet = storageDataSetResolver.Resolve(releaseFile.File);

                        return new FootnotesSubjectMetaViewModel
                        {
                            Filters = await GetFilters(dataSet),
                            Indicators = await GetIndicators(dataSet),
                            SubjectId = subject.Id,
                            SubjectName = releaseFile.Name,
                        };
                    })
                    .ToListAsync();

                return new FootnotesMetaViewModel
                {
                    Subjects = subjectMetaViewModels.ToDictionary(result => result.SubjectId, result => result),
                };
            })
            .HandleFailuresOrOk();
    }

    [HttpPatch("releases/{releaseVersionId:guid}/footnotes")]
    public async Task<ActionResult<Unit>> UpdateFootnotes(Guid releaseVersionId, FootnotesUpdateRequest request)
    {
        return await footnoteService.UpdateFootnotes(releaseVersionId, request).HandleFailuresOrOk();
    }

    private static async Task<Dictionary<Guid, FootnotesIndicatorsMetaViewModel>> GetIndicators(IStorageDataSet dataSet)
    {
        return (await dataSet.ListIndicatorGroups())
            .OrderBy(group => group.Label, LabelComparer)
            .ToDictionary(
                group => group.Id,
                group => new FootnotesIndicatorsMetaViewModel
                {
                    Label = group.Label,
                    Options = group
                        .Indicators.OrderBy(indicator => indicator.Label, LabelComparer)
                        .Select(indicator => new IndicatorMetaViewModel(indicator))
                        .ToList(),
                }
            );
    }

    private static async Task<Dictionary<Guid, FootnotesFilterMetaViewModel>> GetFilters(IStorageDataSet dataSet)
    {
        return (await dataSet.ListFilters(includeItems: true)).ToDictionary(
            filter => filter.Id,
            filter => new FootnotesFilterMetaViewModel
            {
                Hint = filter.Hint,
                Legend = filter.Label,
                Options = filter
                    .FilterGroups.OrderBy(items => items.Label, LabelComparer)
                    .ToDictionary(
                        filterGroup => filterGroup.Id,
                        filterGroup => BuildFilterItemsMetaViewModel(filterGroup, filterGroup.FilterItems)
                    ),
            }
        );
    }

    private static FootnotesFilterGroupsMetaViewModel BuildFilterItemsMetaViewModel(
        FilterGroup filterGroup,
        IEnumerable<FilterItem> filterItems
    )
    {
        return new FootnotesFilterGroupsMetaViewModel
        {
            Label = filterGroup.Label,
            Options = filterItems
                .OrderBy(item => item.Label, LabelComparer)
                .Select(item => new LabelValue(item.Label, item.Id.ToString()))
                .ToList(),
        };
    }
}
