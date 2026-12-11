using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseSlugChanged;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseSlugChanged.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnReleaseSlugChanged;

public class OnReleaseSlugChangedFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();
    private static readonly Guid ReleaseId = Guid.NewGuid();

    private OnReleaseSlugChangedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    private static ReleaseSlugChangedEventDto CreatePayload(bool? isPublicationArchived = null) =>
        new()
        {
            NewReleaseSlug = "this-is-a-new-release-slug",
            PublicationId = PublicationId.ToString(),
            PublicationSlug = "this-is-a-publication-slug",
            IsPublicationArchived = isPublicationArchived,
        };

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Bools), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadContainsPublicationSlug_ThenRefreshReleaseDocumentMessageDtoReturned(
        bool? isPublicationArchived
    )
    {
        // ARRANGE
        var payload = CreatePayload(isPublicationArchived);

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.NotNull(actual);
        Assert.Equal(payload.PublicationSlug, actual.PublicationSlug);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadDoesNotContainPublicationSlug_ThenNothingIsReturned(
        string? blankPublicationSlug
    )
    {
        // ARRANGE
        var payload = new ReleaseSlugChangedEventDto
        {
            NewReleaseSlug = "this-is-a-new-release-slug",
            PublicationId = PublicationId.ToString(),
            PublicationSlug = blankPublicationSlug,
        };

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Equal(OnReleaseSlugChangedOutput.Empty, response);
    }

    [Fact]
    public async Task GivenEvent_WhenPublicationIsArchived_ThenNoReleaseDocumentMessagesAreReturned()
    {
        // ARRANGE
        var payload = CreatePayload(isPublicationArchived: true);

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Empty(response.RefreshReleaseDocumentMessages);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GivenEvent_WhenPayloadIsComplete_ThenRefreshReleaseDataSetDocumentsMessageReturned(
        bool? isPublicationArchived
    )
    {
        // ARRANGE
        var payload = CreatePayload(isPublicationArchived);

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshReleaseDataSetDocumentsMessages);
        Assert.Equal(
            new RefreshReleaseDataSetDocumentsMessageDto
            {
                PublicationId = PublicationId,
                PublicationSlug = payload.PublicationSlug,
                ReleaseId = ReleaseId,
                ReleaseSlug = payload.NewReleaseSlug,
            },
            actual
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenPublicationIdIsBlankOrInvalid_ThenNoDataSetDocumentMessagesAreReturned(
        string? publicationId
    )
    {
        // ARRANGE
        var payload = new ReleaseSlugChangedEventDto
        {
            NewReleaseSlug = "this-is-a-new-release-slug",
            PublicationId = publicationId,
            PublicationSlug = "this-is-a-publication-slug",
        };

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenNewReleaseSlugIsBlank_ThenNoDataSetDocumentMessagesAreReturned(
        string? blankReleaseSlug
    )
    {
        // ARRANGE
        var payload = new ReleaseSlugChangedEventDto
        {
            NewReleaseSlug = blankReleaseSlug,
            PublicationId = PublicationId.ToString(),
            PublicationSlug = "this-is-a-publication-slug",
        };

        var eventGridEvent = new EventGridEventBuilder().WithSubject(ReleaseId.ToString()).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
    }

    [Fact]
    public async Task GivenEvent_WhenSubjectIsAnEmptyGuid_ThenOnlyReleaseDocumentMessagesAreReturned()
    {
        // ARRANGE
        var payload = CreatePayload();

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(Guid.Empty.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Equal(payload.PublicationSlug, actual.PublicationSlug);
        Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAGuid_ThenThrows(string subject)
    {
        // ARRANGE
        var payload = CreatePayload();

        var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT & ASSERT
        await Assert.ThrowsAsync<FormatException>(() =>
            sut.OnReleaseSlugChangedEvent(eventGridEvent, new FunctionContextMockBuilder().Build())
        );
    }
}
