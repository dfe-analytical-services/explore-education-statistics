using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationLatestPublishedReleaseReordered.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationLatestPublishedReleaseReordered;

public class OnPublicationLatestPublishedReleaseReorderedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnPublicationLatestPublishedReleaseReordered))]
    public async Task<OnPublicationLatestPublishedReleaseReorderedOutput> OnPublicationLatestPublishedReleaseReordered(
        [QueueTrigger("%PublicationLatestPublishedReleaseReorderedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<
            PublicationLatestPublishedReleaseReorderedEventDto,
            OnPublicationLatestPublishedReleaseReorderedOutput
        >(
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

    private static OnPublicationLatestPublishedReleaseReorderedOutput BuildReleaseDocumentOutput(
        PublicationLatestPublishedReleaseReorderedEventDto payload
    )
    {
        if (string.IsNullOrEmpty(payload.Slug) || payload.IsPublicationArchived == true)
        {
            return OnPublicationLatestPublishedReleaseReorderedOutput.Empty;
        }

        // Create release document for the release version that has become the latest version
        RefreshReleaseDocumentMessageDto[] refreshReleaseDocumentMessages = [new() { PublicationSlug = payload.Slug }];

        // Remove the previous "latest" release version's release document
        RemoveReleaseDocumentMessageDto[] removeReleaseDocumentMessages = !payload.PreviousReleaseId.IsBlank()
            ? [new RemoveReleaseDocumentMessageDto { ReleaseId = payload.PreviousReleaseId.Value }]
            : [];

        return new OnPublicationLatestPublishedReleaseReorderedOutput
        {
            RefreshReleaseDocumentMessages = refreshReleaseDocumentMessages,
            RemoveReleaseDocumentMessages = removeReleaseDocumentMessages,
        };
    }

    // Unlike release documents, data set documents are kept for archived publications,
    // so they're refreshed whether the publication is archived or not.
    // Refreshing all of the publication's data set documents updates which of its releases has the latest data.
    private static RefreshPublicationDataSetDocumentsMessageDto[] BuildRefreshPublicationDataSetDocumentsMessages(
        Guid? publicationId,
        PublicationLatestPublishedReleaseReorderedEventDto payload
    ) =>
        !publicationId.IsBlank() && !string.IsNullOrEmpty(payload.Slug)
            ? [new() { PublicationId = publicationId, PublicationSlug = payload.Slug }]
            : [];
}
