using GovUk.Education.ExploreEducationStatistics.Common.Options;

namespace GovUk.Education.ExploreEducationStatistics.Common.Utils;

public static class TenantUtils
{
    /// <summary>
    /// Whether a tenant is the given tenant key. A missing tenant counts as "ees", for data that may not have a
    /// tenant yet, e.g. blobs cached before tenants were added.
    /// </summary>
    public static bool Matches(string? tenant, string tenantKey) => (tenant ?? TenantOptions.DefaultKey) == tenantKey;
}
