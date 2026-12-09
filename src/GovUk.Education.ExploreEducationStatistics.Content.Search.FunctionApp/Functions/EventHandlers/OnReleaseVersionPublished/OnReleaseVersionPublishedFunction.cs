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
                Task.FromResult(payload.IsValid() ? CreateOutput(payload) : new OnReleaseVersionPublishedOutput())
        );

    private static OnReleaseVersionPublishedOutput CreateOutput(ReleaseVersionPublishedEventDto payload)
    {
        RefreshReleaseDocumentMessageDto[] refreshReleaseDocumentMessages = [];
        RemoveReleaseDocumentMessageDto[] removeReleaseDocumentMessages = [];
        RefreshPublicationDataSetDocumentsMessageDto[] refreshPublicationDataSetDocumentsMessages = [];
        RefreshReleaseDataSetDocumentsMessageDto[] refreshReleaseDataSetDocumentsMessages = [];

        var isNewLatestRelease = payload.NewlyPublishedReleaseVersionIsForNewLatestRelease;

        // Release documents only exist for the latest release of a publication that isn't archived.
        // There's nothing to do for release documents if this version is for any other release,
        // or if the publication is archived.
        var canRefreshReleaseDocument =
            payload.NewlyPublishedReleaseVersionIsForLatestRelease && payload.IsPublicationArchived != true;

        if (canRefreshReleaseDocument)
        {
            refreshReleaseDocumentMessages = [BuildRefreshReleaseDocumentMessage(payload)];

            // If a new different release has become the latest
            // (i.e. it is not simply a newer version of the existing latest release, and is not the first release),
            // remove the previous latest release's document.
            if (isNewLatestRelease)
            {
                removeReleaseDocumentMessages = [BuildRemoveReleaseDocumentMessage(payload)];
            }
        }

        if (isNewLatestRelease)
        {
            // When a different release becomes the latest, the previous latest release's data set documents
            // need their LatestData flag resetting as well as the new latest release's documents being written.
            // A publication-level data set refresh updates the data sets for both releases in a single command.
            refreshPublicationDataSetDocumentsMessages = [BuildRefreshPublicationDataSetDocumentsMessage(payload)];
        }
        else
        {
            // A release-level data set refresh is used when only the newly published release's data set documents
            // need updating. This is when no other release's LatestData flag changes, i.e. when publishing the first
            // release in a publication, a new version of an existing release, or a new release that's been ordered
            // below the latest in the release series.
            refreshReleaseDataSetDocumentsMessages = [BuildRefreshReleaseDataSetDocumentsMessage(payload)];
        }

        return new OnReleaseVersionPublishedOutput
        {
            RefreshReleaseDocumentMessages = refreshReleaseDocumentMessages,
            RemoveReleaseDocumentMessages = removeReleaseDocumentMessages,
            RefreshPublicationDataSetDocumentsMessages = refreshPublicationDataSetDocumentsMessages,
            RefreshReleaseDataSetDocumentsMessages = refreshReleaseDataSetDocumentsMessages,
        };
    }

    private static RefreshReleaseDocumentMessageDto BuildRefreshReleaseDocumentMessage(
        ReleaseVersionPublishedEventDto payload
    ) => new() { PublicationSlug = payload.PublicationSlug };

    private static RemoveReleaseDocumentMessageDto BuildRemoveReleaseDocumentMessage(
        ReleaseVersionPublishedEventDto payload
    ) => new() { ReleaseId = payload.PreviousLatestPublishedReleaseId };

    private static RefreshPublicationDataSetDocumentsMessageDto BuildRefreshPublicationDataSetDocumentsMessage(
        ReleaseVersionPublishedEventDto payload
    ) => new() { PublicationId = payload.PublicationId, PublicationSlug = payload.PublicationSlug };

    private static RefreshReleaseDataSetDocumentsMessageDto BuildRefreshReleaseDataSetDocumentsMessage(
        ReleaseVersionPublishedEventDto payload
    ) =>
        new()
        {
            PublicationId = payload.PublicationId,
            PublicationSlug = payload.PublicationSlug,
            ReleaseId = payload.ReleaseId,
            ReleaseSlug = payload.ReleaseSlug,
        };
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
