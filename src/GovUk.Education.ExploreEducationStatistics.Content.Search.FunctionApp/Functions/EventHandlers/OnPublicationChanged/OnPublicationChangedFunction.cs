using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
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
            {
                var publicationId = eventDto.GetSubjectAsGuid();

                if (string.IsNullOrEmpty(payload.Slug))
                {
                    return Task.FromResult(OnPublicationChangedOutput.Empty);
                }

                return Task.FromResult(
                    new OnPublicationChangedOutput
                    {
                        RefreshReleaseDocumentMessages =
                            payload.IsPublicationArchived == true
                                ? []
                                : [new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.Slug }],
                        // Unlike release documents, data set documents are kept for archived publications,
                        // so they're refreshed whether the publication is archived or not.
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
