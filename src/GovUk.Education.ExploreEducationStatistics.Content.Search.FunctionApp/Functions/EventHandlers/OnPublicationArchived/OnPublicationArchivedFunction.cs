using Azure.Messaging.EventGrid;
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
                    string.IsNullOrEmpty(payload.PublicationSlug)
                        ? OnPublicationArchivedOutput.Empty
                        : new OnPublicationArchivedOutput
                        {
                            RemovePublicationReleaseDocumentsMessages =
                            [
                                new() { PublicationSlug = payload.PublicationSlug },
                            ],
                        }
                )
        );
}
