using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationArchived.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationArchived;

public class OnPublicationArchivedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnPublicationArchived))]
    public async Task<OnPublicationArchivedOutput> OnPublicationArchived(
        [QueueTrigger("%PublicationArchivedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<PublicationArchivedEventDto, OnPublicationArchivedOutput>(
            context,
            eventDto,
            (payload, _) =>
                Task.FromResult(
                    BuildReleaseDocumentOutput(payload) with
                    {
                        RefreshPublicationDataSetDocumentsMessages = BuildRefreshPublicationDataSetDocumentsMessages(
                            eventDto.GetSubjectAsGuidOrNull(),
                            payload
                        ),
                    }
                )
        );

    private static OnPublicationArchivedOutput BuildReleaseDocumentOutput(PublicationArchivedEventDto payload) =>
        string.IsNullOrEmpty(payload.PublicationSlug)
            ? OnPublicationArchivedOutput.Empty
            : new OnPublicationArchivedOutput
            {
                RemovePublicationReleaseDocumentsMessages = [new() { PublicationSlug = payload.PublicationSlug }],
            };

    // Unlike release documents, data set documents are kept for archived publications.
    // Refreshing them marks them as superseded.
    private static RefreshPublicationDataSetDocumentsMessageDto[] BuildRefreshPublicationDataSetDocumentsMessages(
        Guid? publicationId,
        PublicationArchivedEventDto payload
    ) =>
        !publicationId.IsBlank() && !string.IsNullOrEmpty(payload.PublicationSlug)
            ? [new() { PublicationId = publicationId, PublicationSlug = payload.PublicationSlug }]
            : [];
}
