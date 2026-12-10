using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services;

public class GlossaryService : IGlossaryService
{
    private readonly ContentDbContext _contentDbContext;
    private readonly IOptions<TenantOptions> _tenantOptions;

    public GlossaryService(ContentDbContext contentDbContext, IOptions<TenantOptions> tenantOptions)
    {
        _contentDbContext = contentDbContext;
        _tenantOptions = tenantOptions;
    }

    public async Task<List<GlossaryCategoryViewModel>> GetGlossary()
    {
        var glossaryEntries = await _contentDbContext.GlossaryEntries.ToListAsync();
        return GlossaryUtils.BuildGlossary(glossaryEntries);
    }

    public async Task<Either<ActionResult, GlossaryEntryViewModel>> GetGlossaryEntry(string slug)
    {
        var tenant = _tenantOptions.Value.Key;

        return await _contentDbContext
            .GlossaryEntries.SingleOrNotFoundAsync(e => e.Slug == slug && e.Tenant == tenant)
            .OnSuccess(e => new GlossaryEntryViewModel(Title: e.Title, Slug: e.Slug, Body: e.Body)
            {
                Tenant = e.Tenant,
            });
    }
}
