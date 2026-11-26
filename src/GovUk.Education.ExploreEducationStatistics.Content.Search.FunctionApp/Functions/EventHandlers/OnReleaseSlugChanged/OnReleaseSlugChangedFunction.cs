using Azure.Messaging.EventGrid;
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
                Task.FromResult(
                    string.IsNullOrEmpty(payload.PublicationSlug) || payload.IsPublicationArchived == true
                        ? OnReleaseSlugChangedOutput.Empty
                        : new OnReleaseSlugChangedOutput
                        {
                            RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.PublicationSlug }],
                        }
                )
        );
}
