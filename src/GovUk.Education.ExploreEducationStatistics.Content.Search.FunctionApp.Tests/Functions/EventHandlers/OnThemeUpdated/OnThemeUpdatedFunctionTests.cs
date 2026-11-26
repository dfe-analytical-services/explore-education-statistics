using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Domain;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnThemeUpdated;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnThemeUpdated;

public class OnThemeUpdatedFunctionTests
{
    private readonly ContentApiClientMockBuilder _contentApiMockBuilder = new();

    private OnThemeUpdatedFunction GetSut() =>
        new(
            new EventGridEventHandler(new NullLogger<EventGridEventHandler>()),
            _contentApiMockBuilder.Build(),
            new NullLogger<OnThemeUpdatedFunction>()
        );

    [Fact]
    public void Can_instantiate_SUT() => Assert.NotNull(GetSut());

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    public async Task GivenEvent_WhenThemeContainsNPublications_ThenNMessagesReturned(int numberOfPublications)
    {
        // ARRANGE
        var themeId = Guid.NewGuid();
        var eventDto = new EventGridEventBuilder().WithSubject(themeId.ToString()).Build();
        var sut = GetSut();
        var publications = Enumerable
            .Range(0, numberOfPublications)
            .Select(i => new ReleaseDocumentPublication
            {
                PublicationId = Guid.NewGuid(),
                PublicationSlug = $"publication-slug-{i}",
                LatestReleaseSlug = $"release-slug-{i}",
            })
            .ToArray();

        _contentApiMockBuilder.WhereThemeHasReleaseDocumentPublications(publications);

        // ACT
        var response = await sut.OnThemeUpdated(eventDto, new FunctionContextMockBuilder().Build());

        // ASSERT
        _contentApiMockBuilder.Assert.ReleaseDocumentPublicationsRequestedForThemeId(themeId);
        Assert.Equal(numberOfPublications, response.RefreshReleaseDocumentMessages.Length);
        Assert.Equal(
            publications.Select(p => p.PublicationSlug),
            response.RefreshReleaseDocumentMessages.Select(message => message.PublicationSlug)
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    public async Task GivenEvent_WhenThemeHasNDataSetDocumentPublications_ThenNRefreshPublicationDataSetDocumentsMessagesReturned(
        int numberOfPublications
    )
    {
        // ARRANGE
        var themeId = Guid.NewGuid();
        var eventDto = new EventGridEventBuilder().WithSubject(themeId.ToString()).Build();
        var sut = GetSut();
        var publications = Enumerable
            .Range(0, numberOfPublications)
            .Select(i => new DataSetDocumentPublication
            {
                PublicationId = Guid.NewGuid(),
                PublicationSlug = $"publication-slug-{i}",
            })
            .ToArray();

        _contentApiMockBuilder.WhereThemeHasDataSetDocumentPublications(publications);

        // ACT
        var response = await sut.OnThemeUpdated(eventDto, new FunctionContextMockBuilder().Build());

        // ASSERT
        _contentApiMockBuilder.Assert.DataSetDocumentPublicationsRequestedForThemeId(themeId);
        Assert.Equal(
            publications.Select(p => new RefreshPublicationDataSetDocumentsMessageDto
            {
                PublicationId = p.PublicationId,
                PublicationSlug = p.PublicationSlug,
            }),
            response.RefreshPublicationDataSetDocumentsMessages
        );
    }

    [Fact]
    public async Task GivenEvent_WhenThemeHasReleaseDocumentPublicationsButNoDataSetDocumentPublications_ThenOnlyRefreshReleaseDocumentMessagesReturned()
    {
        // ARRANGE
        var themeId = Guid.NewGuid();
        var eventDto = new EventGridEventBuilder().WithSubject(themeId.ToString()).Build();
        var sut = GetSut();

        _contentApiMockBuilder.WhereThemeHasReleaseDocumentPublications(
            new ReleaseDocumentPublication
            {
                PublicationId = Guid.NewGuid(),
                PublicationSlug = "publication-slug",
                LatestReleaseSlug = "release-slug",
            }
        );
        _contentApiMockBuilder.WhereThemeHasDataSetDocumentPublications();

        // ACT
        var response = await sut.OnThemeUpdated(eventDto, new FunctionContextMockBuilder().Build());

        // ASSERT
        _contentApiMockBuilder.Assert.ReleaseDocumentPublicationsRequestedForThemeId(themeId);
        _contentApiMockBuilder.Assert.DataSetDocumentPublicationsRequestedForThemeId(themeId);
        var actual = Assert.Single(response.RefreshReleaseDocumentMessages);
        Assert.Equal("publication-slug", actual.PublicationSlug);
        Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
    }

    [Fact]
    public async Task GivenEvent_WhenThemeHasDataSetDocumentPublicationsButNoReleaseDocumentPublications_ThenOnlyRefreshPublicationDataSetDocumentsMessagesReturned()
    {
        // ARRANGE
        // e.g. a theme whose only publication is archived, so it has data set documents but no release document
        var themeId = Guid.NewGuid();
        var eventDto = new EventGridEventBuilder().WithSubject(themeId.ToString()).Build();
        var sut = GetSut();
        var publication = new DataSetDocumentPublication
        {
            PublicationId = Guid.NewGuid(),
            PublicationSlug = "archived-publication-slug",
        };

        _contentApiMockBuilder.WhereThemeHasReleaseDocumentPublications();
        _contentApiMockBuilder.WhereThemeHasDataSetDocumentPublications(publication);

        // ACT
        var response = await sut.OnThemeUpdated(eventDto, new FunctionContextMockBuilder().Build());

        // ASSERT
        _contentApiMockBuilder.Assert.ReleaseDocumentPublicationsRequestedForThemeId(themeId);
        _contentApiMockBuilder.Assert.DataSetDocumentPublicationsRequestedForThemeId(themeId);
        Assert.Empty(response.RefreshReleaseDocumentMessages);
        var actual = Assert.Single(response.RefreshPublicationDataSetDocumentsMessages);
        Assert.Equal(publication.PublicationId, actual.PublicationId);
        Assert.Equal(publication.PublicationSlug, actual.PublicationSlug);
    }
}
