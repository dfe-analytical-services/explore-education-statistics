using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemovePublicationReleaseDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationArchived;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationArchived.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnPublicationArchived;

public class OnPublicationArchivedFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();

    private OnPublicationArchivedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    [Fact]
    public async Task GivenEvent_WhenPayloadContainsPublicationSlug_ReturnsExpectedDto()
    {
        var payload = new PublicationArchivedEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();
        var expected = new RemovePublicationReleaseDocumentsMessageDto { PublicationSlug = payload.PublicationSlug };

        var response = await GetSut().OnPublicationArchived(eventGridEvent, new FunctionContextMockBuilder().Build());

        var actual = Assert.Single(response.RemovePublicationReleaseDocumentsMessages);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadDoesNotContainSlug_ThenNothingIsReturned(string? blankSlug)
    {
        var payload = new PublicationArchivedEventDto { PublicationSlug = blankSlug };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var response = await GetSut().OnPublicationArchived(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Equal(OnPublicationArchivedOutput.Empty, response);
    }

    [Fact]
    public async Task GivenEvent_WhenPayloadContainsPublicationSlug_ThenRefreshPublicationDataSetDocumentsMessageReturned()
    {
        var payload = new PublicationArchivedEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();
        var expected = new RefreshPublicationDataSetDocumentsMessageDto
        {
            PublicationId = PublicationId,
            PublicationSlug = payload.PublicationSlug,
        };

        var response = await GetSut().OnPublicationArchived(eventGridEvent, new FunctionContextMockBuilder().Build());

        var actual = Assert.Single(response.RefreshPublicationDataSetDocumentsMessages);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task GivenEvent_WhenSubjectIsAnEmptyGuid_ThenOnlyReleaseDocumentMessagesAreReturned()
    {
        var payload = new PublicationArchivedEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(Guid.Empty.ToString())
            .WithPayload(payload)
            .Build();

        var response = await GetSut().OnPublicationArchived(eventGridEvent, new FunctionContextMockBuilder().Build());

        Assert.Single(response.RemovePublicationReleaseDocumentsMessages);
        Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAGuid_ThenThrows(string subject)
    {
        var payload = new PublicationArchivedEventDto { PublicationSlug = "publication-slug" };
        var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).WithPayload(payload).Build();

        await Assert.ThrowsAsync<FormatException>(() =>
            GetSut().OnPublicationArchived(eventGridEvent, new FunctionContextMockBuilder().Build())
        );
    }
}
