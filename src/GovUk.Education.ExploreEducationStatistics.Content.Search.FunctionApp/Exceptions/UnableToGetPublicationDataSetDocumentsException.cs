namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Exceptions;

/// <summary>
/// Exception thrown when the call to the Content API to retrieve the data set documents of a publication fails
/// </summary>
public class UnableToGetPublicationDataSetDocumentsException(
    string publicationSlug,
    string errorMessage,
    bool publicationNotFound = false
)
    : Exception(
        $"""
        Unable to get the Data Set Documents for publication "{publicationSlug}". Error: "{errorMessage}"
        """
    )
{
    /// <summary>
    /// Whether the call failed because the Content API did not find the publication.
    /// </summary>
    public bool PublicationNotFound { get; } = publicationNotFound;
}
