namespace GovUk.Education.ExploreEducationStatistics.Common.ViewModels;

public record DataSetFileFilterHierarchyTierViewModel(
    int Level,
    Guid FilterId,
    Guid? ChildFilterId,
    Dictionary<string, List<Guid>> Hierarchy
);
