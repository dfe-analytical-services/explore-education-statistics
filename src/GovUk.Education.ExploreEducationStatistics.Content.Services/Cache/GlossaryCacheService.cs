using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces.Cache;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Cache;

public class GlossaryCacheService(
    IGlossaryService glossaryService,
    IPublicBlobCacheService publicBlobCacheService,
    IOptions<TenantOptions> tenantOptions,
    ILogger<GlossaryCacheService> logger
) : IGlossaryCacheService
{
    public async Task<List<GlossaryCategoryViewModel>> GetGlossary()
    {
        var glossary = await publicBlobCacheService.GetOrCreateAsync(
            cacheKey: new GlossaryCacheKey(),
            createIfNotExistsFn: glossaryService.GetGlossary,
            logger: logger
        );

        // Keep empty categories, as the glossary page shows every letter.
        return glossary
            .Select(category =>
                category with
                {
                    Entries = category
                        .Entries.Where(entry => TenantUtils.Matches(entry.Tenant, tenantOptions.Value.Key))
                        .ToList(),
                }
            )
            .ToList();
    }

    public Task<List<GlossaryCategoryViewModel>> UpdateGlossary()
    {
        return publicBlobCacheService.Update(
            cacheKey: new GlossaryCacheKey(),
            createFn: glossaryService.GetGlossary,
            logger: logger
        );
    }
}
