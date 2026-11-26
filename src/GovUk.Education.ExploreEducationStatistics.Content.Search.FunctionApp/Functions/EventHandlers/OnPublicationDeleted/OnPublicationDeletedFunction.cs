using Azure.Messaging.EventGrid;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationDeleted.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using Microsoft.Azure.Functions.Worker;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationDeleted;

public class OnPublicationDeletedFunction(IEventGridEventHandler eventGridEventHandler)
{
    [Function(nameof(OnPublicationDeleted))]
    public async Task<OnPublicationDeletedOutput> OnPublicationDeleted(
        [QueueTrigger("%PublicationDeletedQueueName%")] EventGridEvent eventDto,
        FunctionContext context
    ) =>
        await eventGridEventHandler.Handle<PublicationDeletedEventDto, OnPublicationDeletedOutput>(
            context,
            eventDto,
            (payload, _) =>
                Task.FromResult(
                    BuildReleaseDocumentOutput(payload) with
                    {
                        RemoveDataSetDocumentsMessages = BuildRemoveDataSetDocumentsMessages(
                            eventDto.GetSubjectAsGuidOrNull()
                        ),
                    }
                )
        );

    private static OnPublicationDeletedOutput BuildReleaseDocumentOutput(PublicationDeletedEventDto payload) =>
        new()
        {
            RemoveReleaseDocumentMessages =
                payload
                    .ReleaseIds?.Distinct()
                    .Select(releaseId => new RemoveReleaseDocumentMessageDto { ReleaseId = releaseId })
                    .ToArray()
                ?? [],
        };

    // Unlike release documents, data set documents are kept for archived publications,
    // so a deleted publication may have them whether it was archived or not.
    // Removing by publication id alone removes all of the publication's data set documents.
    private static RemoveDataSetDocumentsMessageDto[] BuildRemoveDataSetDocumentsMessages(Guid? publicationId) =>
        !publicationId.IsBlank() ? [new() { PublicationId = publicationId }] : [];
}
