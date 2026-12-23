namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseChanged.Dtos;

public class ReleaseChangedEventDto
{
    public string? ReleaseSlug { get; init; }
    public Guid? PublicationId { get; init; }
    public string? PublicationSlug { get; init; }
    public bool? IsPublicationArchived { get; init; }
}
