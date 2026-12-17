#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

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
        var tenant = _tenantOptions.Value.Key;
        var glossaryEntries = await _contentDbContext.GlossaryEntries.Where(e => e.Tenant == tenant).ToListAsync();
        return GlossaryUtils.BuildGlossary(glossaryEntries);
    }

    public async Task<Either<ActionResult, GlossaryEntryViewModel>> GetGlossaryEntry(string slug)
    {
        var tenant = _tenantOptions.Value.Key;

        // TODO EGS white-labelling (FP4-T2): nothing enforces unique slugs within a tenant, so two of the tenant's
        // entries with the same slug (e.g. added manually by mistake) make this throw an error.
        return await _contentDbContext
            .GlossaryEntries.SingleOrNotFoundAsync(e => e.Slug == slug && e.Tenant == tenant)
            .OnSuccess(e => new GlossaryEntryViewModel(Title: e.Title, Slug: e.Slug, Body: e.Body));
    }
}
