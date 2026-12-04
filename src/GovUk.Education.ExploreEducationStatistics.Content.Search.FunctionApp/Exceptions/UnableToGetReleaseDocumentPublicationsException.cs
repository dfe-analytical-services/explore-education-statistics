namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Exceptions;

/// <summary>
/// Exception thrown when the call to the Content API to retrieve the list of publications which have release
/// documents fails
/// </summary>
public class UnableToGetReleaseDocumentPublicationsException(string errorMessage)
    : Exception($"Unable to get Release Document Publications. Error: {errorMessage}");
