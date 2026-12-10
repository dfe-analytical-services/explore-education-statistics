using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces.Cache;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Cache;

public class MethodologyCacheService(
    IMethodologyService methodologyService,
    IPublicBlobCacheService publicBlobCacheService,
    IOptions<TenantOptions> tenantOptions,
    ILogger<MethodologyCacheService> logger
) : IMethodologyCacheService
{
    public async Task<Either<ActionResult, List<AllMethodologiesThemeViewModel>>> GetSummariesTree()
    {
        var tree = await publicBlobCacheService.GetOrCreateAsync(
            cacheKey: new AllMethodologiesCacheKey(),
            createIfNotExistsFn: methodologyService.GetSummariesTree,
            logger: logger
        );

        return tree.OnSuccess(themes =>
            themes.Where(theme => TenantUtils.Matches(theme.Tenant, tenantOptions.Value.Key)).ToList()
        );
    }

    public Task<Either<ActionResult, List<AllMethodologiesThemeViewModel>>> UpdateSummariesTree()
    {
        logger.LogInformation("Updating cached Methodology Tree");

        return publicBlobCacheService.Update(
            cacheKey: new AllMethodologiesCacheKey(),
            createFn: methodologyService.GetSummariesTree,
            logger: logger
        );
    }
}
