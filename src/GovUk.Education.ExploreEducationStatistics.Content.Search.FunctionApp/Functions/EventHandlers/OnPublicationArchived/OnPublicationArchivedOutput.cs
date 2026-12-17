using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemovePublicationReleaseDocuments.Dto;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationArchived;

public record OnPublicationArchivedOutput
{
    [QueueOutput("%RemovePublicationReleaseDocumentsQueueName%")]
    public RemovePublicationReleaseDocumentsMessageDto[] RemovePublicationReleaseDocumentsMessages { get; init; } = [];

    [QueueOutput("%RefreshPublicationDataSetDocumentsQueueName%")]
    public RefreshPublicationDataSetDocumentsMessageDto[] RefreshPublicationDataSetDocumentsMessages { get; init; } =
    [];

    public static OnPublicationArchivedOutput Empty => new();
}
