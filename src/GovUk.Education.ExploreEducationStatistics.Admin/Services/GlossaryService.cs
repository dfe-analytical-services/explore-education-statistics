#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class GlossaryService : IGlossaryService
{
    private readonly ContentDbContext _contentDbContext;

    public GlossaryService(ContentDbContext contentDbContext)
    {
        _contentDbContext = contentDbContext;
    }

    public async Task<List<GlossaryCategoryViewModel>> GetGlossary()
    {
        var glossaryEntries = await _contentDbContext.GlossaryEntries.ToListAsync();
        return GlossaryUtils.BuildGlossary(glossaryEntries);
    }

    public async Task<Either<ActionResult, GlossaryEntryViewModel>> GetGlossaryEntry(string slug)
    {
        // TODO EGS white-labelling (FP4-T2): this looks entries up by slug alone, and nothing enforces unique slugs, so two entries with the
        // same slug (e.g. one per tenant or two added manually with the same slug by mistake) make this throw an error.
        // Until Admin filters by tenant, we should keep glossary slugs unique across all tenants.
        return await _contentDbContext
            .GlossaryEntries.SingleOrNotFoundAsync(e => e.Slug == slug)
            .OnSuccess(e => new GlossaryEntryViewModel(Title: e.Title, Slug: e.Slug, Body: e.Body));
    }
}
