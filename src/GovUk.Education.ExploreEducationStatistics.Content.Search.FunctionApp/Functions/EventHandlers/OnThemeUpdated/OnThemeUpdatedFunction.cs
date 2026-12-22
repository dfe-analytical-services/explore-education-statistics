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
                var themeId = eventDto.GetSubjectAsGuid();

                // Look up publications for this theme which have release documents
                var publicationsWithReleaseDocuments = await contentApiClient.GetReleaseDocumentPublications(
                    themeId,
                    ct
                );

                logger.LogInformation(
                    "Refreshing Release Documents for Theme {ThemeId}: Publications {@Publications}",
                    themeId,
                    publicationsWithReleaseDocuments
                );

                // Look up publications for this theme which have data set documents
                // Unlike release documents, data set documents are kept for archived publications,
                // so these publications can include archived ones.
                var publicationsWithDataSetDocuments = await contentApiClient.GetDataSetDocumentPublications(
                    themeId,
                    ct
                );

                logger.LogInformation(
                    "Refreshing Data Set Documents for Theme {ThemeId}: Publications {@Publications}",
                    themeId,
                    publicationsWithDataSetDocuments
                );

                return new OnThemeUpdatedOutput
                {
                    RefreshReleaseDocumentMessages =
                    [
                        .. publicationsWithReleaseDocuments.Select(p => new RefreshReleaseDocumentMessageDto
                        {
                            PublicationSlug = p.PublicationSlug,
                        }),
                    ],
                    RefreshPublicationDataSetDocumentsMessages =
                    [
                        .. publicationsWithDataSetDocuments.Select(p => new RefreshPublicationDataSetDocumentsMessageDto
                        {
                            PublicationId = p.PublicationId,
                            PublicationSlug = p.PublicationSlug,
                        }),
                    ],
                };
            }
        );
}
