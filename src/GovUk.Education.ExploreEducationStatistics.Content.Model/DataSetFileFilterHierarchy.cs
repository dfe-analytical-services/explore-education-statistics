#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Content.Model;

public record DataSetFileFilterHierarchy(
    List<Guid> FilterIds, // in order
    List<Dictionary<string, List<Guid>>> Tiers // also in order
);
