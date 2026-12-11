#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Admin.Requests;

public record FootnotesReorderRequest
{
    public List<Guid> FootnoteIds { get; set; } = new();
}
