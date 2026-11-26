using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseVersionPublished.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseVersionPublished;

public class OnReleaseVersionPublishedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnReleaseVersionPublished))]
    public async Task<OnReleaseVersionPublishedOutput> OnReleaseVersionPublished(
        [QueueTrigger("%ReleaseVersionPublishedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<ReleaseVersionPublishedEventDto, OnReleaseVersionPublishedOutput>(
            context,
            eventDto,
            (payload, _) =>
                Task.FromResult(
                    payload.IsValid()
                        ? new OnReleaseVersionPublishedOutput
                        {
                            RefreshReleaseDocumentMessages = BuildRefreshReleaseDocumentMessages(payload),
                            RemoveReleaseDocumentMessages = BuildRemoveReleaseDocumentMessages(payload),
                            RefreshPublicationDataSetDocumentsMessages =
                                BuildRefreshPublicationDataSetDocumentsMessages(payload),
                            RefreshReleaseDataSetDocumentsMessages = BuildRefreshReleaseDataSetDocumentsMessages(
                                payload
                            ),
                        }
                        : new OnReleaseVersionPublishedOutput()
                )
        );

    private static RefreshReleaseDocumentMessageDto[] BuildRefreshReleaseDocumentMessages(
        ReleaseVersionPublishedEventDto payload
    ) =>
        CanRefreshReleaseDocument(payload)
            ? [new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.PublicationSlug }]
            : [];

    private static RemoveReleaseDocumentMessageDto[] BuildRemoveReleaseDocumentMessages(
        ReleaseVersionPublishedEventDto payload
    ) =>
        CanRefreshReleaseDocument(payload) && payload.NewlyPublishedReleaseVersionIsForNewLatestRelease
            ? [new RemoveReleaseDocumentMessageDto { ReleaseId = payload.PreviousLatestPublishedReleaseId }]
            : [];

    // Release documents are only maintained for the latest release of a publication that isn't archived.
    private static bool CanRefreshReleaseDocument(ReleaseVersionPublishedEventDto payload) =>
        payload.NewlyPublishedReleaseVersionIsForLatestRelease && payload.IsPublicationArchived != true;

    // When a different release becomes the latest, the previous latest release's data set documents
    // need their LatestData flag resetting as well as the new latest release's documents being written.
    // A publication refresh is used to update both releases in a single command.
    // This is never sent alongside a release data set refresh.
    private static RefreshPublicationDataSetDocumentsMessageDto[] BuildRefreshPublicationDataSetDocumentsMessages(
        ReleaseVersionPublishedEventDto payload
    ) =>
        payload.NewlyPublishedReleaseVersionIsForNewLatestRelease
            ?
            [
                new RefreshPublicationDataSetDocumentsMessageDto
                {
                    PublicationId = payload.PublicationId,
                    PublicationSlug = payload.PublicationSlug,
                },
            ]
            : [];

    // A release data set refresh is used when only the newly published release's data set documents need updating.
    // This is when no other release's LatestData flag changes, e.g. when publishing the first release in a publication,
    // a new version of an existing release, or a new release that's been ordered below the latest in the release series.
    // This is never sent alongside a publication data set refresh.
    private static RefreshReleaseDataSetDocumentsMessageDto[] BuildRefreshReleaseDataSetDocumentsMessages(
        ReleaseVersionPublishedEventDto payload
    ) =>
        !payload.NewlyPublishedReleaseVersionIsForNewLatestRelease
            ?
            [
                new RefreshReleaseDataSetDocumentsMessageDto
                {
                    PublicationId = payload.PublicationId,
                    PublicationSlug = payload.PublicationSlug,
                    ReleaseId = payload.ReleaseId,
                    ReleaseSlug = payload.ReleaseSlug,
                },
            ]
            : [];
}

public record OnReleaseVersionPublishedOutput
{
    [QueueOutput("%RefreshReleaseDocumentQueueName%")]
    public RefreshReleaseDocumentMessageDto[] RefreshReleaseDocumentMessages { get; init; } = [];

    [QueueOutput("%RemoveReleaseDocumentQueueName%")]
    public RemoveReleaseDocumentMessageDto[] RemoveReleaseDocumentMessages { get; init; } = [];

    [QueueOutput("%RefreshPublicationDataSetDocumentsQueueName%")]
    public RefreshPublicationDataSetDocumentsMessageDto[] RefreshPublicationDataSetDocumentsMessages { get; init; } =
    [];

    [QueueOutput("%RefreshReleaseDataSetDocumentsQueueName%")]
    public RefreshReleaseDataSetDocumentsMessageDto[] RefreshReleaseDataSetDocumentsMessages { get; init; } = [];
}
