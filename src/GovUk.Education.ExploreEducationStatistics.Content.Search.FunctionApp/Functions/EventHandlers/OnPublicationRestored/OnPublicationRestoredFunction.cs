using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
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
            {
                var publicationId = eventDto.GetSubjectAsGuid();

                if (string.IsNullOrEmpty(payload.PublicationSlug))
                {
                    return Task.FromResult(OnPublicationRestoredOutput.Empty);
                }

                return Task.FromResult(
                    new OnPublicationRestoredOutput
                    {
                        RefreshReleaseDocumentMessages =
                        [
                            new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.PublicationSlug },
                        ],
                        // Unlike release documents, data set documents are kept for archived publications.
                        // Refreshing them marks them as no longer superseded.
                        RefreshPublicationDataSetDocumentsMessages =
                        [
                            new RefreshPublicationDataSetDocumentsMessageDto
                            {
                                PublicationId = publicationId,
                                PublicationSlug = payload.PublicationSlug,
                            },
                        ],
                    }
                );
            }
        );
}
