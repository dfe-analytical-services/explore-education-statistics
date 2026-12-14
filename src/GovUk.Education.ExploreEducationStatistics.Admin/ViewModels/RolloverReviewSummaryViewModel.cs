#nullable enable
namespace GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;

/// <summary>
/// What still needs a person's attention in a rollover release, for the action banners on the Data uploads, Data
/// blocks and Footnotes tabs, and the rollover box on the Checklist tab.
/// </summary>
public record RolloverReviewSummaryViewModel
{
    /// <summary>Rolled-over data files that haven't been replaced or kept unchanged yet.</summary>
    public required int DataFilesNeedingReview { get; init; }

    public required RolloverDependentsReviewSummaryViewModel DataBlocks { get; init; }

    public required RolloverDependentsReviewSummaryViewModel Footnotes { get; init; }

    public required RolloverChecklistSummaryViewModel Checklist { get; init; }
}

/// <summary>
/// What's left to do before a rollover release can be published, for the rollover box on the Checklist tab.
/// </summary>
public record RolloverChecklistSummaryViewModel
{
    /// <summary>Rolled-over data files that haven't been updated or kept unchanged, and swapped in, yet.</summary>
    public required int DataFilesNotUpdated { get; init; }

    public required int DataBlocksNeedingReview { get; init; }

    public required int FootnotesNeedingReview { get; init; }

    /// <summary>Content sections, of any type, with an empty text block, plus accordion sections with no content.</summary>
    public required int ContentSectionsNeedingText { get; init; }

    /// <summary>
    /// No rolled-over item is left to review, including data blocks and footnotes that are validated but still
    /// waiting for their data file to be swapped in, and no content section needs text.
    /// </summary>
    public required bool AllResolved { get; init; }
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
