using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationChanged;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationChanged.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnPublicationChanged;

public class OnPublicationChangedFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();

    private OnPublicationChangedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Bools), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadContainsSlugAndPublicationIsNotArchived_ThenRefreshReleaseDocumentMessageDtoReturned(
        bool? isPublicationArchived
    )
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto
        {
            Slug = "this-is-a-publication-slug",
            IsPublicationArchived = isPublicationArchived,
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.NotNull(actual);
        Assert.Equal(payload.Slug, actual.PublicationSlug);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadDoesNotContainSlug_ThenNothingIsReturned(string? blankSlug)
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto { Slug = blankSlug };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Equal(OnPublicationChangedOutput.Empty, response);
    }

    [Fact]
    public async Task GivenEvent_WhenPublicationIsArchived_ThenNoReleaseDocumentMessagesAreReturned()
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto
        {
            Slug = "this-is-a-publication-slug",
            IsPublicationArchived = true,
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        Assert.Empty(response.RefreshReleaseDocumentMessages);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GivenEvent_WhenPayloadContainsSlug_ThenRefreshPublicationDataSetDocumentsMessageReturned(
        bool? isPublicationArchived
    )
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto
        {
            Slug = "this-is-a-publication-slug",
            IsPublicationArchived = isPublicationArchived,
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshPublicationDataSetDocumentsMessages);
        Assert.Equal(
            new RefreshPublicationDataSetDocumentsMessageDto
            {
                PublicationId = PublicationId,
                PublicationSlug = payload.Slug,
            },
            actual
        );
    }

    [Fact]
    public async Task GivenEvent_WhenSubjectIsAnEmptyGuid_ThenOnlyReleaseDocumentMessagesAreReturned()
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto { Slug = "this-is-a-publication-slug" };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(Guid.Empty.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build());

        // ASSERT
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Equal(payload.Slug, actual.PublicationSlug);
        Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAGuid_ThenThrows(string subject)
    {
        // ARRANGE
        var payload = new PublicationChangedEventDto { Slug = "this-is-a-publication-slug" };

        var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT & ASSERT
        await Assert.ThrowsAsync<FormatException>(() =>
            sut.OnPublicationChanged(eventGridEvent, new FunctionContextMockBuilder().Build())
        );
    }
}
