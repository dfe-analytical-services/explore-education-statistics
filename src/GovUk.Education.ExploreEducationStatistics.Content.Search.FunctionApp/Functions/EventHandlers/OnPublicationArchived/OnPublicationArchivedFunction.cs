using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemovePublicationReleaseDocuments.Dto;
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
            {
                var publicationId = eventDto.GetSubjectAsGuid();

                if (string.IsNullOrEmpty(payload.PublicationSlug))
                {
                    return Task.FromResult(OnPublicationArchivedOutput.Empty);
                }

                return Task.FromResult(
                    new OnPublicationArchivedOutput
                    {
                        RemovePublicationReleaseDocumentsMessages =
                        [
                            new RemovePublicationReleaseDocumentsMessageDto
                            {
                                PublicationSlug = payload.PublicationSlug,
                            },
                        ],
                        // Unlike release documents, data set documents are kept for archived publications.
                        // Refreshing them marks them as superseded.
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
