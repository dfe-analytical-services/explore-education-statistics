using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;

namespace GovUk.Education.ExploreEducationStatistics.Common.Utils;

public static class GeographicLevelUtils
{
    private static readonly Lazy<IReadOnlyDictionary<GeographicLevel, GeographicCsvColumns>> GeographicLevelCsvColumns =
        new(() =>
            new Dictionary<GeographicLevel, GeographicCsvColumns>
            {
                { GeographicLevel.Country, new GeographicCsvColumns(Codes: ["country_code"], Name: "country_name") },
                {
                    GeographicLevel.EnglishDevolvedArea,
                    new GeographicCsvColumns(Codes: ["english_devolved_area_code"], Name: "english_devolved_area_name")
                },
                {
                    GeographicLevel.Institution,
                    new GeographicCsvColumns(Codes: ["institution_id"], Name: "institution_name")
                },
                { GeographicLevel.LocalAuthority, new LocalAuthorityCsvColumns() },
                {
                    GeographicLevel.LocalAuthorityDistrict,
                    new GeographicCsvColumns(Codes: ["lad_code"], Name: "lad_name")
                },
                {
                    GeographicLevel.LocalEnterprisePartnership,
                    new GeographicCsvColumns(
                        Codes: ["local_enterprise_partnership_code"],
                        Name: "local_enterprise_partnership_name"
                    )
                },
                {
                    GeographicLevel.LocalSkillsImprovementPlanArea,
                    new GeographicCsvColumns(Codes: ["lsip_code"], Name: "lsip_name")
                },
                {
                    GeographicLevel.MayoralCombinedAuthority,
                    new GeographicCsvColumns(
                        Codes: ["mayoral_combined_authority_code"],
                        Name: "mayoral_combined_authority_name"
                    )
                },
                {
                    GeographicLevel.MultiAcademyTrust,
                    new GeographicCsvColumns(Codes: ["trust_id"], Name: "trust_name")
                },
                {
                    GeographicLevel.OpportunityArea,
                    new GeographicCsvColumns(Codes: ["opportunity_area_code"], Name: "opportunity_area_name")
                },
                {
                    GeographicLevel.ParliamentaryConstituency,
                    new GeographicCsvColumns(Codes: ["pcon_code"], Name: "pcon_name")
                },
                {
                    GeographicLevel.PlanningArea,
                    new GeographicCsvColumns(Codes: ["planning_area_code"], Name: "planning_area_name")
                },
                { GeographicLevel.Provider, new ProviderCsvColumns() },
                { GeographicLevel.Region, new GeographicCsvColumns(Codes: ["region_code"], Name: "region_name") },
                { GeographicLevel.RscRegion, new GeographicCsvColumns(Codes: [], Name: "rsc_region_lead_name") },
                { GeographicLevel.School, new SchoolCsvColumns() },
                { GeographicLevel.Sponsor, new GeographicCsvColumns(Codes: ["sponsor_id"], Name: "sponsor_name") },
                { GeographicLevel.Ward, new GeographicCsvColumns(Codes: ["ward_code"], Name: "ward_name") },
                { GeographicLevel.PoliceForceArea, new GeographicCsvColumns(Codes: ["pfa_code"], Name: "pfa_name") },
                { GeographicLevel.Campus, new GeographicCsvColumns(Codes: ["campus_code"], Name: "campus_name") },
            }
        );

    private static readonly Lazy<IReadOnlyDictionary<string, GeographicLevel>> CsvColumnsToGeographicLevelLazy = new(
        () =>
            GeographicLevelCsvColumns.Value.Aggregate(
                new Dictionary<string, GeographicLevel>(),
                (acc, pair) =>
                {
                    var columns = new List<string>(pair.Value.Codes) { pair.Value.Name };

                    foreach (var column in columns)
                    {
                        acc[column] = pair.Key;
                    }

                    return acc;
                }
            )
    );

    public static readonly IReadOnlyList<GeographicLevel> Levels = EnumUtil.GetEnums<GeographicLevel>();

    public static readonly IReadOnlyList<string> OrderedCodes = EnumUtil
        .GetEnumValues<GeographicLevel>()
        .NaturalOrder()
        .ToList();

    public static readonly IReadOnlyList<string> OrderedLabels = EnumUtil
        .GetEnumLabels<GeographicLevel>()
        .NaturalOrder()
        .ToList();

    /// <summary>
    /// Geographic levels which can be the parent of a <see cref="GeographicLevel.Campus"/>.
    /// </summary>
    public static readonly IReadOnlySet<GeographicLevel> CampusParentLevels = new HashSet<GeographicLevel>
    {
        GeographicLevel.School,
        GeographicLevel.Provider,
        GeographicLevel.Institution,
    };

    /// <summary>
    /// Determines if a set of geographic levels counts as a sole geographic level.
    /// This is true if there is one level, or if there are only campuses and one campus parent level
    /// (e.g. School + Campus), as campus rows always appear alongside rows for their parent.
    /// </summary>
    public static bool IsSoleGeographicLevel(this IReadOnlyCollection<GeographicLevel> levels)
    {
        if (levels.Count == 1)
        {
            return true;
        }

        return levels.Count == 2
            && levels.Contains(GeographicLevel.Campus)
            && levels.Any(level => CampusParentLevels.Contains(level));
    }

    public static GeographicCsvColumns CsvColumns(this GeographicLevel level) => GeographicLevelCsvColumns.Value[level];

    public static string[] CsvCodeColumns(this GeographicLevel level) => level.CsvColumns().Codes;

    public static string CsvNameColumn(this GeographicLevel level) => level.CsvColumns().Name;

    public static IReadOnlyDictionary<string, GeographicLevel> CsvColumnsToGeographicLevel =>
        CsvColumnsToGeographicLevelLazy.Value;

    public record GeographicCsvColumns(string[] Codes, string Name);

    public record SchoolCsvColumns() : GeographicCsvColumns(Codes: [Urn, LaEstab], Name: "school_name")
    {
        public const string Urn = "school_urn";

        public const string LaEstab = "school_laestab";
    }

    public record ProviderCsvColumns() : GeographicCsvColumns(Codes: [Ukprn], Name: "provider_name")
    {
        public const string Ukprn = "provider_ukprn";
    }

    public record LocalAuthorityCsvColumns() : GeographicCsvColumns(Codes: [NewCode, OldCode], Name: "la_name")
    {
        public const string OldCode = "old_la_code";

        public const string NewCode = "new_la_code";
    }
}
