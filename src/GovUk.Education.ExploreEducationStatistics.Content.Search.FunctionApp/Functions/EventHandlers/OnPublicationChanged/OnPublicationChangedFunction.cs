using Azure.Messaging.EventGrid;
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
                    string.IsNullOrEmpty(payload.Slug) || payload.IsPublicationArchived == true
                        ? OnPublicationChangedOutput.Empty
                        : new OnPublicationChangedOutput
                        {
                            RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.Slug }],
                        }
                )
        );
}
