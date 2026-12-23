namespace GovUk.Education.ExploreEducationStatistics.Common.ViewModels;

public record GlossaryEntryViewModel(string Title, string Slug, string Body)
{
    /// <summary>
    /// The entry's tenant. This will be null in glossaries cached before tenants were added,
    /// which will be treated as "ees" for backwards-compatibility.
    /// </summary>
    public string? Tenant { get; init; }
}

public record GlossaryCategoryViewModel(char Heading, List<GlossaryEntryViewModel> Entries)
{
    // ReSharper disable once StringLiteralTypo
    private static readonly char[] AzCharArray = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray();

    public static Dictionary<char, GlossaryCategoryViewModel> BuildGlossaryCategories()
    {
        return AzCharArray.ToDictionary(
            c => c,
            c => new GlossaryCategoryViewModel(Heading: c, Entries: new List<GlossaryEntryViewModel>())
        );
    }
}
