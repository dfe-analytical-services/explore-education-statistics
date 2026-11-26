using Azure.Messaging.EventGrid;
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
                    string.IsNullOrEmpty(payload.PublicationSlug)
                        ? OnPublicationRestoredOutput.Empty
                        : new OnPublicationRestoredOutput
                        {
                            RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.PublicationSlug }],
                        }
                )
        );
}
