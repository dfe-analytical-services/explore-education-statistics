using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationChanged.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationChanged;

public class OnPublicationChangedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnPublicationChanged))]
    public async Task<OnPublicationChangedOutput> OnPublicationChanged(
        [QueueTrigger("%PublicationChangedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<PublicationChangedEventDto, OnPublicationChangedOutput>(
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

    private static OnPublicationChangedOutput BuildReleaseDocumentOutput(PublicationChangedEventDto payload) =>
        string.IsNullOrEmpty(payload.Slug) || payload.IsPublicationArchived == true
            ? OnPublicationChangedOutput.Empty
            : new OnPublicationChangedOutput
            {
                RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.Slug }],
            };

    // Unlike release documents, data set documents are kept for archived publications,
    // so they're refreshed whether the publication is archived or not.
    private static RefreshPublicationDataSetDocumentsMessageDto[] BuildRefreshPublicationDataSetDocumentsMessages(
        Guid? publicationId,
        PublicationChangedEventDto payload
    ) =>
        !publicationId.IsBlank() && !string.IsNullOrEmpty(payload.Slug)
            ? [new() { PublicationId = publicationId, PublicationSlug = payload.Slug }]
            : [];
}
