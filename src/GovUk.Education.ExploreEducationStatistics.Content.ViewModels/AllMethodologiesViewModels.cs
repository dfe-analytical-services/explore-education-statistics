namespace GovUk.Education.ExploreEducationStatistics.Content.ViewModels;

public class AllMethodologiesThemeViewModel : IComparable<AllMethodologiesThemeViewModel>
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The theme's tenant. This will be null in trees cached before tenants were added,
    /// which count as "ees" for backwards-compatibility.
    /// </summary>
    public string? Tenant { get; set; }

    public List<AllMethodologiesPublicationViewModel> Publications { get; set; } = [];

    public void RemovePublicationNodesWithoutMethodologiesAndSort()
    {
        Publications = Publications.Where(publication => publication.Methodologies.Any()).ToList();
        Publications.Sort();
    }

    public int CompareTo(AllMethodologiesThemeViewModel? other)
    {
        if (ReferenceEquals(this, other))
            return 0;
        if (ReferenceEquals(null, other))
            return 1;
        return string.Compare(Title, other.Title, StringComparison.Ordinal);
    }
}

public class AllMethodologiesPublicationViewModel : IComparable<AllMethodologiesPublicationViewModel>
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public List<MethodologyVersionSummaryViewModel> Methodologies { get; set; } = new();

    public int CompareTo(AllMethodologiesPublicationViewModel? other)
    {
        if (ReferenceEquals(this, other))
            return 0;
        if (ReferenceEquals(null, other))
            return 1;
        return string.Compare(Title, other.Title, StringComparison.Ordinal);
    }
}
