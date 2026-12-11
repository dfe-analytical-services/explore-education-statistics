using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationRestored;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationRestored.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnPublicationRestored;

public class OnPublicationRestoredFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();

    private OnPublicationRestoredFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    [Fact]
    public async Task GivenEvent_WhenPayloadContainsPublicationSlug_ReturnsExpectedDto()
    {
        var payload = new PublicationRestoredEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();
        var expected = new RefreshReleaseDocumentMessageDto { PublicationSlug = payload.PublicationSlug };

        var response = await GetSut().OnPublicationRestored(eventGridEvent, new FunctionContextMockBuilder().Build());

        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadDoesNotContainSlug_ThenNothingIsReturned(string? blankSlug)
    {
        var payload = new PublicationRestoredEventDto { PublicationSlug = blankSlug };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var response = await GetSut().OnPublicationRestored(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Equal(OnPublicationRestoredOutput.Empty, response);
    }

    [Fact]
    public async Task GivenEvent_WhenPayloadContainsPublicationSlug_ThenRefreshPublicationDataSetDocumentsMessageReturned()
    {
        var payload = new PublicationRestoredEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();
        var expected = new RefreshPublicationDataSetDocumentsMessageDto
        {
            PublicationId = PublicationId,
            PublicationSlug = payload.PublicationSlug,
        };

        var response = await GetSut().OnPublicationRestored(eventGridEvent, new FunctionContextMockBuilder().Build());

        var actual = Assert.Single(response.RefreshPublicationDataSetDocumentsMessages);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task GivenEvent_WhenSubjectIsAnEmptyGuid_ThenOnlyReleaseDocumentMessagesAreReturned()
    {
        var payload = new PublicationRestoredEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(Guid.Empty.ToString())
            .WithPayload(payload)
            .Build();

        var response = await GetSut().OnPublicationRestored(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAGuid_ThenThrows(string subject)
    {
        var payload = new PublicationRestoredEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).WithPayload(payload).Build();

        await Assert.ThrowsAsync<FormatException>(() =>
            GetSut().OnPublicationRestored(eventGridEvent, new FunctionContextMockBuilder().Build())
        );
    }
}
