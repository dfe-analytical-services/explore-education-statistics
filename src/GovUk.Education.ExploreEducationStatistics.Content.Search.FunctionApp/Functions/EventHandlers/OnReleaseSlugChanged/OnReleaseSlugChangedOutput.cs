using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseSlugChanged;

public record OnReleaseSlugChangedOutput
{
    [QueueOutput("%RefreshReleaseDocumentQueueName%")]
    public RefreshReleaseDocumentMessageDto[] RefreshReleaseDocumentMessages { get; init; } = [];

    [QueueOutput("%RefreshReleaseDataSetDocumentsQueueName%")]
    public RefreshReleaseDataSetDocumentsMessageDto[] RefreshReleaseDataSetDocumentsMessages { get; init; } = [];

    public static OnReleaseSlugChangedOutput Empty => new();
}
