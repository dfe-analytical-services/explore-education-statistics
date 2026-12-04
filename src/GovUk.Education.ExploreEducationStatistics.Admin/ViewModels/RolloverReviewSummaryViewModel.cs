#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;

/// <summary>
/// What still needs a person's attention in a rollover release, for the action banners on the Data uploads, Data
/// blocks and Footnotes tabs. Every count is zero for a release that isn't a rollover.
/// </summary>
public record RolloverReviewSummaryViewModel
{
    /// <summary>Rolled-over data files that haven't been replaced or kept unchanged yet.</summary>
    public required int DataFilesNeedingReview { get; init; }

    public required RolloverDependentsReviewSummaryViewModel DataBlocks { get; init; }

    public required RolloverDependentsReviewSummaryViewModel Footnotes { get; init; }
}

/// <summary>
/// Data blocks or footnotes that still need reviewing, split by whether they can be validated yet.
/// </summary>
public record RolloverDependentsReviewSummaryViewModel
{
    /// <summary>
    /// Items that can't be validated yet, because none of their data files has had its replacement's mapping
    /// confirmed.
    /// </summary>
    public required int AwaitingDataFile { get; init; }

    /// <summary>How many different data files the <see cref="AwaitingDataFile"/> items are waiting on.</summary>
    public required int DataFilesAwaited { get; init; }

    /// <summary>Items that can be validated now.</summary>
    public required int ReadyToValidate { get; init; }
}
