using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationLatestPublishedReleaseReordered;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnPublicationLatestPublishedReleaseReordered.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnPublicationLatestPublishedReleaseReordered;

public class OnPublicationLatestPublishedReleaseReorderedFunctionTests
{
    private static readonly Guid PublicationId = Guid.NewGuid();

    private OnPublicationLatestPublishedReleaseReorderedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Bools), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadContainsSlugAndPublicationIsNotArchived_ThenRefreshReleaseDocumentsReturned(
        bool? isPublicationArchived
    )
    {
        // ARRANGE
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto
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
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

        // ASSERT
        Assert.NotNull(response);
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.NotNull(actual);
        Assert.Equal(payload.Slug, actual.PublicationSlug);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GivenEvent_OnlyWhenPayloadContainsPreviousReleaseId_ThenRemoveReleaseDocumentReturned(
        bool hasPreviousReleaseId
    )
    {
        // ARRANGE
        Guid? previousReleaseId = hasPreviousReleaseId ? Guid.NewGuid() : null;

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(
                new PublicationLatestPublishedReleaseReorderedEventDto
                {
                    Slug = "this-is-a-publication-slug",
                    PreviousReleaseId = previousReleaseId,
                }
            )
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

        // ASSERT
        Assert.NotNull(response);

        RemoveReleaseDocumentMessageDto[] expected = hasPreviousReleaseId
            ? [new RemoveReleaseDocumentMessageDto { ReleaseId = previousReleaseId! }]
            : [];
        Assert.Equal(expected, response.RemoveReleaseDocumentMessages);
    }

    [Theory]
    [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
    public async Task GivenEvent_WhenPayloadDoesNotContainSlug_ThenNothingIsReturned(string? blankSlug)
    {
        // ARRANGE
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto { Slug = blankSlug };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

        // ASSERT
        Assert.Equal(OnPublicationLatestPublishedReleaseReorderedOutput.Empty, response);
    }

    [Fact]
    public async Task GivenEvent_WhenPublicationIsArchived_ThenNoReleaseDocumentMessagesAreReturned()
    {
        // ARRANGE
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto
        {
            Slug = "this-is-a-publication-slug",
            PreviousReleaseId = Guid.NewGuid(),
            IsPublicationArchived = true,
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

        // ASSERT
        Assert.Empty(response.RefreshReleaseDocumentMessages);
        Assert.Empty(response.RemoveReleaseDocumentMessages);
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
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto
        {
            Slug = "this-is-a-publication-slug",
            PreviousReleaseId = Guid.NewGuid(),
            IsPublicationArchived = isPublicationArchived,
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(PublicationId.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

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
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto
        {
            Slug = "this-is-a-publication-slug",
            PreviousReleaseId = Guid.NewGuid(),
        };

        var eventGridEvent = new EventGridEventBuilder()
            .WithSubject(Guid.Empty.ToString())
            .WithPayload(payload)
            .Build();

        var sut = GetSut();

        // ACT
        var response = await sut.OnPublicationLatestPublishedReleaseReordered(
            eventGridEvent,
            new FunctionContextMockBuilder().Build()
        );

        // ASSERT
        Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Single(response.RemoveReleaseDocumentMessages);
        Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public async Task GivenEvent_WhenSubjectIsNotAGuid_ThenThrows(string subject)
    {
        // ARRANGE
        var payload = new PublicationLatestPublishedReleaseReorderedEventDto
        {
            Slug = "this-is-a-publication-slug",
            PreviousReleaseId = Guid.NewGuid(),
        };

        var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).WithPayload(payload).Build();

        var sut = GetSut();

        // ACT & ASSERT
        await Assert.ThrowsAsync<FormatException>(() =>
            sut.OnPublicationLatestPublishedReleaseReordered(eventGridEvent, new FunctionContextMockBuilder().Build())
        );
    }
}
