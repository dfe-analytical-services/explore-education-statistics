#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Admin.Options;

public class AppOptions
{
    public const string Section = "App";

    public string Url { get; init; } = string.Empty;

    public bool EnableSwagger { get; init; }

    public bool EnableThemeDeletion { get; init; }

    public bool EnableEinPublishedPageDeletion { get; init; }

    public bool EnableReleaseRollover { get; init; }

    /// <summary>
    /// Comma-separated domains that URLs can be embedded from in release content, or "none" to turn embedding off.
    /// Not set means <see cref="DefaultPermittedEmbedUrlDomains"/>.
    /// </summary>
    /// <remarks>
    /// The public site's CSP allows framing the same domains, from its PERMITTED_EMBED_URL_DOMAINS setting. Both are
    /// set from the release pipeline's "permittedEmbedUrlDomains" variable.
    /// </remarks>
    public string? PermittedEmbedUrlDomains { get; init; }

    /// <summary>
    /// The domains EES embeds from, used when <see cref="PermittedEmbedUrlDomains"/> isn't set.
    /// </summary>
    public static readonly string[] DefaultPermittedEmbedUrlDomains =
    [
        "https://department-for-education.shinyapps.io",
        "https://dfe-analytical-services.github.io",
    ];

    public string[] GetPermittedEmbedUrlDomains()
    {
        if (PermittedEmbedUrlDomains is null)
        {
            return DefaultPermittedEmbedUrlDomains;
        }

        if (PermittedEmbedUrlDomains.Trim().Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        return PermittedEmbedUrlDomains
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(domain => domain.TrimEnd('/'))
            .ToArray();
    }
}
