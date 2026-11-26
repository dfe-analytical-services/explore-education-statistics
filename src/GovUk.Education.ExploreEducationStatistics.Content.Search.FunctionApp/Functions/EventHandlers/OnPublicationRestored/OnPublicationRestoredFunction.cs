using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationRestored.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationRestored;

public class OnPublicationRestoredFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnPublicationRestored))]
    public async Task<OnPublicationRestoredOutput> OnPublicationRestored(
        [QueueTrigger("%PublicationRestoredQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<PublicationRestoredEventDto, OnPublicationRestoredOutput>(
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

    private static OnPublicationRestoredOutput BuildReleaseDocumentOutput(PublicationRestoredEventDto payload) =>
        string.IsNullOrEmpty(payload.PublicationSlug)
            ? OnPublicationRestoredOutput.Empty
            : new OnPublicationRestoredOutput
            {
                RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.PublicationSlug }],
            };

    // Unlike release documents, data set documents are kept for archived publications.
    // Refreshing them marks them as no longer superseded.
    private static RefreshPublicationDataSetDocumentsMessageDto[] BuildRefreshPublicationDataSetDocumentsMessages(
        Guid? publicationId,
        PublicationRestoredEventDto payload
    ) =>
        !publicationId.IsBlank() && !string.IsNullOrEmpty(payload.PublicationSlug)
            ? [new() { PublicationId = publicationId, PublicationSlug = payload.PublicationSlug }]
            : [];
}
