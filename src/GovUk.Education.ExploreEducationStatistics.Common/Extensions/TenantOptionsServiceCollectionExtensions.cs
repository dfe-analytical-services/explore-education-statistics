using GovUk.Education.ExploreEducationStatistics.Common.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GovUk.Education.ExploreEducationStatistics.Common.Extensions;

public static class TenantOptionsServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="TenantOptions"/> from the "Tenant" configuration section, using the default key if the
    /// key is missing or blank.
    /// </summary>
    public static IServiceCollection AddTenantOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<TenantOptions>()
            .Bind(configuration.GetSection(TenantOptions.Section))
            .PostConfigure(options =>
            {
                if (string.IsNullOrWhiteSpace(options.Key))
                {
                    options.Key = TenantOptions.DefaultKey;
                }
            });

        return services;
    }
}
