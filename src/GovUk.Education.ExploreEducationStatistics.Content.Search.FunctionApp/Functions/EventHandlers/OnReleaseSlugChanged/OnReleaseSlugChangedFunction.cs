using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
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
                    BuildReleaseDocumentOutput(payload) with
                    {
                        RefreshReleaseDataSetDocumentsMessages = BuildRefreshReleaseDataSetDocumentsMessages(
                            eventDto.GetSubjectAsGuidOrNull(),
                            payload
                        ),
                    }
                )
        );

    private static OnReleaseSlugChangedOutput BuildReleaseDocumentOutput(ReleaseSlugChangedEventDto payload) =>
        string.IsNullOrEmpty(payload.PublicationSlug) || payload.IsPublicationArchived == true
            ? OnReleaseSlugChangedOutput.Empty
            : new OnReleaseSlugChangedOutput
            {
                RefreshReleaseDocumentMessages = [new() { PublicationSlug = payload.PublicationSlug }],
            };

    // Unlike release documents, data set documents are kept for archived publications,
    // so they're refreshed whether the publication is archived or not.
    private static RefreshReleaseDataSetDocumentsMessageDto[] BuildRefreshReleaseDataSetDocumentsMessages(
        Guid? releaseId,
        ReleaseSlugChangedEventDto payload
    )
    {
        // The publication id is a string in the payload. An id that isn't a valid Guid is treated as blank.
        Guid? publicationId = Guid.TryParse(payload.PublicationId, out var id) ? id : null;

        return
            !publicationId.IsBlank()
            && !string.IsNullOrEmpty(payload.PublicationSlug)
            && !releaseId.IsBlank()
            && !string.IsNullOrEmpty(payload.NewReleaseSlug)
            ?
            [
                new()
                {
                    PublicationId = publicationId,
                    PublicationSlug = payload.PublicationSlug,
                    ReleaseId = releaseId,
                    ReleaseSlug = payload.NewReleaseSlug,
                },
            ]
            : [];
    }
}
