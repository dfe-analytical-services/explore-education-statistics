using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Api.Controllers.Releases;
using GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.Builders.Releases;
using GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.MockBuilders;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Xunit;

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.Controllers.Releases;

public abstract class ReleaseSearchableDocumentsControllerTests
{
    private readonly ReleaseSearchableDocumentsServiceMockBuilder _releaseSearchableDocumentsService = new();

    private const string PublicationSlug = "test-publication";

    public class GetLatestReleaseAsSearchableDocumentTests : ReleaseSearchableDocumentsControllerTests
    {
        [Fact]
        public async Task WhenServiceReturnsSearchableDocument_ReturnsOk()
        {
            // Arrange
            var searchableDocument = new ReleaseSearchableDocumentDtoBuilder().Build();
            _releaseSearchableDocumentsService.WhereHasSearchableDocument(searchableDocument);

            var sut = BuildController();

            // Act
            var result = await sut.GetLatestReleaseAsSearchableDocument(PublicationSlug);

            // Assert
            _releaseSearchableDocumentsService.Assert.GetLatestReleaseAsSearchableDocumentWasCalled(PublicationSlug);
            result.AssertOkResult(searchableDocument);
        }

        [Fact]
        public async Task WhenServiceReturnsNotFound_ReturnsNotFound()
        {
            // Arrange
            _releaseSearchableDocumentsService.WhereGetLatestReleaseAsSearchableDocumentReturnsNotFound();

            var sut = BuildController();

            // Act
            var result = await sut.GetLatestReleaseAsSearchableDocument(PublicationSlug);

            // Assert
            _releaseSearchableDocumentsService.Assert.GetLatestReleaseAsSearchableDocumentWasCalled(PublicationSlug);
            result.AssertNotFoundResult();
        }
    }

    public class GetReleaseSearchableDocumentPublicationsTests : ReleaseSearchableDocumentsControllerTests
    {
        private static readonly ReleaseSearchableDocumentPublicationDto[] SearchableDocumentPublications =
        [
            new()
            {
                PublicationId = Guid.NewGuid(),
                PublicationSlug = "publication-1",
                LatestReleaseId = Guid.NewGuid(),
                LatestReleaseSlug = "2024-25",
            },
            new()
            {
                PublicationId = Guid.NewGuid(),
                PublicationSlug = "publication-2",
                LatestReleaseId = Guid.NewGuid(),
                LatestReleaseSlug = "2025-26",
            },
        ];

        [Fact]
        public async Task WhenServiceReturnsSearchableDocumentPublications_ReturnsOk()
        {
            // Arrange
            _releaseSearchableDocumentsService.WhereHasSearchableDocumentPublications(SearchableDocumentPublications);

            var sut = BuildController();

            // Act
            var result = await sut.GetReleaseSearchableDocumentPublications();

            // Assert
            _releaseSearchableDocumentsService.Assert.GetReleaseSearchableDocumentPublicationsWasCalled();
            Assert.Equal(SearchableDocumentPublications, result);
        }

        [Fact]
        public async Task WhenThemeIdIsProvided_PassesThemeIdToService()
        {
            // Arrange
            var themeId = Guid.NewGuid();
            _releaseSearchableDocumentsService.WhereHasSearchableDocumentPublications(SearchableDocumentPublications);

            var sut = BuildController();

            // Act
            var result = await sut.GetReleaseSearchableDocumentPublications(themeId);

            // Assert
            _releaseSearchableDocumentsService.Assert.GetReleaseSearchableDocumentPublicationsWasCalled(themeId);
            Assert.Equal(SearchableDocumentPublications, result);
        }
    }

    private ReleaseSearchableDocumentsController BuildController() => new(_releaseSearchableDocumentsService.Build());
}
