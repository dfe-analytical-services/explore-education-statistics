namespace GovUk.Education.ExploreEducationStatistics.Common.Options;

/// <summary>
/// The tenant (brand) this environment runs as, set by the "Tenant__Key" app setting. Register it with
/// <see cref="Extensions.TenantOptionsServiceCollectionExtensions.AddTenantOptions"/>.
/// </summary>
/// <remarks>
/// Deployments only accept known keys, which the app settings Bicep files check with @allowed, and Production
/// always uses "ees".
/// </remarks>
public class TenantOptions
{
    public const string Section = "Tenant";

    public const string DefaultKey = "ees";

    /// <summary>
    /// The tenant's key, e.g. "ees" or "egs". "ees" if the app setting is missing or blank.
    /// </summary>
    public string Key { get; set; } = DefaultKey;
}
