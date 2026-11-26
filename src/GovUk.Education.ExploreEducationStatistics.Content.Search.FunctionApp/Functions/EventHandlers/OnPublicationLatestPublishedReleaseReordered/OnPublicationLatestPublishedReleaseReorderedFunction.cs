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
            {
                var publicationId = eventDto.GetSubjectAsGuid();

                if (string.IsNullOrEmpty(payload.Slug))
                {
                    return Task.FromResult(OnPublicationLatestPublishedReleaseReorderedOutput.Empty);
                }

                return Task.FromResult(
                    new OnPublicationLatestPublishedReleaseReorderedOutput
                    {
                        // Refresh the release document for the release version that has become the latest version
                        RefreshReleaseDocumentMessages =
                            payload.IsPublicationArchived == true
                                ? []
                                : [new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.Slug }],
                        // Remove the previous "latest" release version's release document
                        RemoveReleaseDocumentMessages =
                            payload.IsPublicationArchived == true || payload.PreviousReleaseId.IsBlank()
                                ? []
                                : [new RemoveReleaseDocumentMessageDto { ReleaseId = payload.PreviousReleaseId.Value }],
                        // Unlike release documents, data set documents are kept for archived publications,
                        // so they're refreshed whether the publication is archived or not.
                        // Refreshing all of the publication's data set documents updates which of the releases has the
                        // latest data flag.
                        RefreshPublicationDataSetDocumentsMessages =
                        [
                            new RefreshPublicationDataSetDocumentsMessageDto
                            {
                                PublicationId = publicationId,
                                PublicationSlug = payload.Slug,
                            },
                        ],
                    }
                );
            }
        );
}
