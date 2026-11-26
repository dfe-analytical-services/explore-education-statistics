using GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.Builders.DataSets;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets.Dtos;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace GovUk.Education.ExploreEducationStatistics.Content.Api.Tests.MockBuilders;

public class DataSetSearchableDocumentsServiceMockBuilder
{
    private readonly Mock<IDataSetSearchableDocumentsService> _mock = new(MockBehavior.Strict);

    private DataSetSearchableDocumentDto[]? _searchableDocuments;

    private DataSetSearchableDocumentKeyDto[] _searchableDocumentKeys = [];

    private DataSetSearchableDocumentPublicationDto[] _searchableDocumentPublications = [];

    public DataSetSearchableDocumentsServiceMockBuilder()
    {
        _mock
            .Setup(m =>
                m.GetReleaseDataSetSearchableDocuments(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(() => _searchableDocuments ?? [new DataSetSearchableDocumentDtoBuilder().Build()]);

        _mock
            .Setup(m => m.GetPublicationDataSetSearchableDocuments(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _searchableDocuments ?? [new DataSetSearchableDocumentDtoBuilder().Build()]);

        _mock
            .Setup(m => m.GetDataSetSearchableDocumentKeys(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _searchableDocumentKeys);

        _mock
            .Setup(m => m.GetDataSetSearchableDocumentPublications(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _searchableDocumentPublications);
    }

    public IDataSetSearchableDocumentsService Build() => _mock.Object;

    public DataSetSearchableDocumentsServiceMockBuilder WhereHasSearchableDocuments(
        params DataSetSearchableDocumentDto[] searchableDocuments
    )
    {
        _searchableDocuments = searchableDocuments;
        return this;
    }

    public DataSetSearchableDocumentsServiceMockBuilder WhereHasSearchableDocumentKeys(
        params DataSetSearchableDocumentKeyDto[] searchableDocumentKeys
    )
    {
        _searchableDocumentKeys = searchableDocumentKeys;
        return this;
    }

    public DataSetSearchableDocumentsServiceMockBuilder WhereHasSearchableDocumentPublications(
        params DataSetSearchableDocumentPublicationDto[] searchableDocumentPublications
    )
    {
        _searchableDocumentPublications = searchableDocumentPublications;
        return this;
    }

    public DataSetSearchableDocumentsServiceMockBuilder WhereGetReleaseDataSetSearchableDocumentsReturnsNotFound()
    {
        _mock
            .Setup(m =>
                m.GetReleaseDataSetSearchableDocuments(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new NotFoundResult());

        return this;
    }

    public DataSetSearchableDocumentsServiceMockBuilder WhereGetPublicationDataSetSearchableDocumentsReturnsNotFound()
    {
        _mock
            .Setup(m => m.GetPublicationDataSetSearchableDocuments(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotFoundResult());

        return this;
    }

    public Asserter Assert => new(_mock);

    public class Asserter(Mock<IDataSetSearchableDocumentsService> mock)
    {
        public void GetReleaseDataSetSearchableDocumentsWasCalled(
            string? publicationSlug = null,
            string? releaseSlug = null
        )
        {
            mock.Verify(
                m =>
                    m.GetReleaseDataSetSearchableDocuments(
                        It.Is<string>(actual => publicationSlug == null || actual == publicationSlug),
                        It.Is<string>(actual => releaseSlug == null || actual == releaseSlug),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Once
            );
        }

        public void GetPublicationDataSetSearchableDocumentsWasCalled(string? publicationSlug = null)
        {
            mock.Verify(
                m =>
                    m.GetPublicationDataSetSearchableDocuments(
                        It.Is<string>(actual => publicationSlug == null || actual == publicationSlug),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Once
            );
        }

        public void GetDataSetSearchableDocumentKeysWasCalled()
        {
            mock.Verify(m => m.GetDataSetSearchableDocumentKeys(It.IsAny<CancellationToken>()), Times.Once);
        }

        public void GetDataSetSearchableDocumentPublicationsWasCalled(Guid? themeId = null)
        {
            mock.Verify(
                m =>
                    m.GetDataSetSearchableDocumentPublications(
                        It.Is<Guid?>(actual => actual == themeId),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Once
            );
        }
    }
}
