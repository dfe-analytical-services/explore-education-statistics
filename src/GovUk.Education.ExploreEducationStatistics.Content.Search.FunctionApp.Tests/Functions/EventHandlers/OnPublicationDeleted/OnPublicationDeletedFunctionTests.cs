using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationDeleted;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationDeleted.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnPublicationDeleted;

public class OnPublicationDeletedFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();

    private OnPublicationDeletedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    [Fact]
    public void CanInstantiateSut() => Assert.NotNull(GetSut());

    [Fact]
    public async Task GivenEvent_WhenPayloadContainsReleaseIds_ReturnsExpectedDtos()
    {
        Guid[] releaseIds = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(new PublicationDeletedEventDto { ReleaseIds = releaseIds })
            .Build();

        var response = await GetSut().OnPublicationDeleted(eventGridEvent, new FunctionContextMockBuilder().Build());

        var expected = releaseIds
            .Select(releaseId => new RemoveReleaseDocumentMessageDto { ReleaseId = releaseId })
            .ToArray();

        Assert.Equal(expected, response.RemoveReleaseDocumentMessages);
    }

    [Fact]
    public async Task GivenEvent_WhenPayloadDoesNotContainReleaseIds_ThenNoReleaseDocumentMessagesAreReturned()
    {
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(new PublicationDeletedEventDto())
            .Build();

        var response = await GetSut().OnPublicationDeleted(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Empty(response.RemoveReleaseDocumentMessages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GivenEvent_WhenSubjectIsPublicationId_ThenRemoveDataSetDocumentsMessageReturned(
        bool hasReleaseIds
    )
    {
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(
                new PublicationDeletedEventDto
                {
                    PublicationSlug = "publication-slug",
                    ReleaseIds = hasReleaseIds ? [Guid.NewGuid()] : null,
                }
            )
            .Build();

        var response = await GetSut().OnPublicationDeleted(eventGridEvent, new FunctionContextMockBuilder().Build());

        var actual = Assert.Single(response.RemoveDataSetDocumentsMessages);
        Assert.Equal(new RemoveDataSetDocumentsMessageDto { PublicationId = PublicationId }, actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAPublicationId_ThenOnlyReleaseDocumentMessagesAreReturned(
        string subject
    )
    {
        Guid[] releaseIds = [Guid.NewGuid(), Guid.NewGuid()];

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(subject)
            .WithPayload(new PublicationDeletedEventDto { ReleaseIds = releaseIds })
            .Build();

        var response = await GetSut().OnPublicationDeleted(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Equal(2, response.RemoveReleaseDocumentMessages.Length);
        Assert.Empty(response.RemoveDataSetDocumentsMessages);
    }
}
