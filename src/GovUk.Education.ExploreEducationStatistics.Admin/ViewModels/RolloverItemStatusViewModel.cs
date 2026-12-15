#nullable enable
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;

public record RolloverItemStatusViewModel
{
    [JsonConverter(typeof(StringEnumConverter))]
    public required RolloverDependentStatus Status { get; init; }

    public List<Guid> PendingDataFileIds { get; init; } = [];
}

public enum RolloverDependentStatus
{
    DataFilePending,
    ValidationRequired,
    ValidatedUnchanged,
    ValidatedWithChanges,
}
