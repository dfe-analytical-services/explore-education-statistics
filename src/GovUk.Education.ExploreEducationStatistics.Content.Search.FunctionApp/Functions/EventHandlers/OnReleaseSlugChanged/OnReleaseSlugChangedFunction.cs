using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseSlugChanged.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseSlugChanged;

public class OnReleaseSlugChangedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnReleaseSlugChangedEvent))]
    public async Task<OnReleaseSlugChangedOutput> OnReleaseSlugChangedEvent(
        [QueueTrigger("%ReleaseSlugChangedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<ReleaseSlugChangedEventDto, OnReleaseSlugChangedOutput>(
            context,
            eventDto,
            (payload, _) =>
            {
                var releaseId = eventDto.GetSubjectAsGuid();

                if (string.IsNullOrEmpty(payload.PublicationSlug))
                {
                    return Task.FromResult(OnReleaseSlugChangedOutput.Empty);
                }

                return Task.FromResult(
                    new OnReleaseSlugChangedOutput
                    {
                        RefreshReleaseDocumentMessages =
                            payload.IsPublicationArchived == true
                                ? []
                                : [new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.PublicationSlug }],
                        // Unlike release documents, data set documents are kept for archived publications,
                        // so they're refreshed whether the publication is archived or not.
                        RefreshReleaseDataSetDocumentsMessages =
                            payload.PublicationId.IsBlank() || string.IsNullOrEmpty(payload.NewReleaseSlug)
                                ? []
                                :
                                [
                                    new RefreshReleaseDataSetDocumentsMessageDto
                                    {
                                        PublicationId = payload.PublicationId.Value,
                                        PublicationSlug = payload.PublicationSlug,
                                        ReleaseId = releaseId,
                                        ReleaseSlug = payload.NewReleaseSlug,
                                    },
                                ],
                    }
                );
            }
        );
}
