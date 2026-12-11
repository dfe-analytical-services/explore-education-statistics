using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Clients.ContentApi;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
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
    public async Task<OnThemeUpdatedOutput> OnThemeUpdated(
        [QueueTrigger("%ThemeUpdatedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<ThemeUpdatedEventDto, OnThemeUpdatedOutput>(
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

                // Unlike release documents, data set documents are kept for archived publications,
                // so these publications can include archived ones.
                var dataSetDocumentPublicationsForTheme = await contentApiClient.GetDataSetDocumentPublications(
                    themeId,
                    ct
                );

                logger.LogInformation(
                    "Refreshing Data Set Documents for Theme {ThemeId}: Publications {@Publications}",
                    themeId,
                    dataSetDocumentPublicationsForTheme
                );

                return new OnThemeUpdatedOutput
                {
                    RefreshReleaseDocumentMessages =
                    [
                        .. publicationsForTheme.Select(p => new RefreshReleaseDocumentMessageDto
                        {
                            PublicationSlug = p.PublicationSlug,
                        }),
                    ],
                    RefreshPublicationDataSetDocumentsMessages =
                    [
                        .. dataSetDocumentPublicationsForTheme.Select(
                            p => new RefreshPublicationDataSetDocumentsMessageDto
                            {
                                PublicationId = p.PublicationId,
                                PublicationSlug = p.PublicationSlug,
                            }
                        ),
                    ],
                };
            }
        );
}
