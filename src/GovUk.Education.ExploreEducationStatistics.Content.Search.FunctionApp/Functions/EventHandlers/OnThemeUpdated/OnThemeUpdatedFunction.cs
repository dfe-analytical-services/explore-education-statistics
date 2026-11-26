using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Clients.ContentApi;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnThemeUpdated.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnThemeUpdated;

public class OnThemeUpdatedFunction(
    IEventGridEventHandler eventGridEventHandler,
    IContentApiClient contentApiClient,
    ILogger<OnThemeUpdatedFunction> logger
)
{
    [Function(nameof(OnThemeUpdated))]
    [QueueOutput("%RefreshReleaseDocumentQueueName%")]
    public async Task<RefreshReleaseDocumentMessageDto[]> OnThemeUpdated(
        [QueueTrigger("%ThemeUpdatedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<ThemeUpdatedEventDto, RefreshReleaseDocumentMessageDto[]>(
            context,
            eventDto,
            async (_, ct) =>
            {
                // Look up Publications for this Theme
                var themeId = eventDto.GetSubjectAsGuid();

                var publicationsForTheme = await contentApiClient.GetReleaseDocumentPublications(themeId, ct);

                logger.LogInformation(
                    "Refreshing Release Documents for Theme {ThemeId}: Publications {@Publications}",
                    themeId,
                    publicationsForTheme
                );

                return publicationsForTheme
                    .Select(p => new RefreshReleaseDocumentMessageDto { PublicationSlug = p.PublicationSlug })
                    .ToArray();
            }
        );
}
