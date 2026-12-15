using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Clients.ContentApi;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Domain;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Exceptions;
using Microsoft.Extensions.Logging;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.CheckSearchableDocuments;

public class ReleaseVersionSummaryRetriever(
    Func<IContentApiClient> contentApiClientFactory,
    ILogger<ReleaseVersionSummaryRetriever> logger
) : IReleaseVersionSummaryRetriever
{
    public async Task<IList<ReleaseVersionSummary>> GetAllPublishedReleaseVersionSummaries(
        CancellationToken cancellationToken = default
    )
    {
        // Retrieve the publications which have release documents, including the latest published release slug of each
        var contentApiClient = contentApiClientFactory();
        var publications = await contentApiClient.GetReleaseDocumentPublications(cancellationToken: cancellationToken);

        // Get the latest published release version summary for each of the releases
        return await publications
            .ToAsyncEnumerable()
            .Select(
                async (publication, ct) =>
                {
                    try
                    {
                        return await contentApiClient.GetReleaseVersionSummary(
                            publication.PublicationSlug,
                            publication.LatestReleaseSlug,
                            cancellationToken: ct
                        );
                    }
                    catch (UnableToGetReleaseVersionSummaryException ex)
                    {
                        logger.LogError(
                            ex,
                            "Call to ContentApi GetReleaseVersionSummary failed: {PublicationSlug} {LatestReleaseSlug}",
                            publication.PublicationSlug,
                            publication.LatestReleaseSlug
                        );
                        return null;
                    }
                }
            )
            .OfType<ReleaseVersionSummary>()
            .ToArrayAsync(cancellationToken);
    }
}
