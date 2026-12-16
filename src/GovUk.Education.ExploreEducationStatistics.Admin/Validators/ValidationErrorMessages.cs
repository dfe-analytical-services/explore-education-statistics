namespace GovUk.Education.ExploreEducationStatistics.Admin.Validators;

public enum ValidationErrorMessages
{
    // Title
    TitleNotUnique,

    // Slug
    SlugNotUnique,
    ReleaseSlugUsedByRedirect,
    PublicationSlugNotUnique,
    PublicationSlugUsedByRedirect,
    MethodologySlugNotUnique,
    MethodologySlugUsedByRedirect,

    // Partial date
    PartialDateNotValid,

    // Release rollover
    RolloverSourceReleaseMustBeInSamePublication,
    RolloverSourceReleaseMustBePublished,
    RolloverDataFileNotAwaitingReview,
    RolloverDataFileReplacementInProgress,

    // Content
    IncorrectContentBlockTypeForUpdate,
    ContentBlockAlreadyAttachedToContentSection,
    ContentSectionNotAttachedToRelease,
    ContentBlockNotAttachedToRelease,
    EmbedBlockUrlDomainNotPermitted,

    // User Management
    UserAlreadyExists,
    UserAlreadyHasResourceRole,
    UserAlreadyHasMorePowerfulRole,
    UserIsAlreadyBauUser,
    UserIsAlreadyStandardUser,

    // Invite
    InviteNotFound,
    InvalidEmailAddress,
    NoInvitableEmails,
    NotAllReleasesBelongToPublication,

    // Methodology
    MethodologyCannotDependOnPublishedRelease,
    MethodologyCannotDependOnRelease,
    CannotAdoptMethodologyAlreadyLinkedToPublication,

    // Methodology published update
    MethodologyPublishedCannotBeFutureDate,
    MethodologyNotPublished,

    // Theme
    ThemeDoesNotExist,

    // File
    CannotOverwriteFile,
    FileCannotBeEmpty,
    FileTypeInvalid,
    FileSizeLimitExceeded,

    // Data file
    CannotRemoveDataFilesUntilImportComplete,
    CannotRemoveDataFilesOnceReleaseApproved,
    FileTypeMustBeData,
    FileIdsShouldBeDistinct,
    IncorrectNumberOfFileIds,

    // Meta file
    UnableToFindMetadataFileToDelete,

    // Data replacement
    ReplacementMustBeValid,
    ReplacementImportMustBeComplete,

    // Release approval
    PublishedReleaseCannotBeUnapproved,
    PublishDateCannotBeEmpty,
    PublishDateCannotBeScheduled,

    // Release version update
    ReleaseVersionNotPublished,
    UpdateRequestForPublishedReleaseVersionInvalid,
    ReleaseUndergoingPublishing,

    // Release checklist errors
    DataFileImportsMustBeCompleted,
    DataFileReplacementsMustBeCompleted,
    ReleaseNoteRequired,
    PublicDataGuidanceRequired,
    EmptyContentSectionExists,
    GenericSectionsContainEmptyHtmlBlock,
    RelatedDashboardsSectionContainsEmptyHtmlBlock,
    ReleaseMustContainKeyStatOrNonEmptyHeadlineBlock,
    SummarySectionContainsEmptyHtmlBlock,
    WarningSectionContainsEmptyHtmlBlock,
    PublicApiDataSetImportsMustBeCompleted,
    PublicApiDataSetCancellationsMustBeResolved,
    PublicApiDataSetFailuresMustBeResolved,
    PublicApiDataSetMappingsMustBeCompleted,
    RolloverDataFilesRequireReview,
    RolloverDataBlocksRequireReview,
    RolloverFootnotesRequireReview,

    // Data guidance
    DataGuidanceDataSetNotAttachedToRelease,

    // Release checklist warnings
    NoMethodology,
    NoNextReleaseDate,
    NoDataFiles,
    NoFootnotesOnSubjects,
    NoFeaturedTables,
    NoPublicPreReleaseAccessList,
    MethodologyNotApproved,
    UnresolvedComments,
    MissingUpdatedApiDataSet,
    ReleaseSummarySectionContainsHtmlBlock,

    // Footnotes
    FootnotesDifferFromReleaseFootnotes,

    // Key statistics
    DataBlockShouldBeUnattached,
    ProvidedKeyStatIdsDifferFromReleaseKeyStatIds,

    // Featured tables
    DataBlockAlreadyHasFeaturedTable,
    ProvidedFeaturedTableIdsDifferFromReleaseFeaturedTableIds,

    // Education in numbers
    EinProvidedPageIdsDifferFromActualPageIds,
    EinProvidedSectionIdsDifferFromActualSectionIds,
    EinProvidedBlockIdsDifferFromActualBlockIds,
    EinProvidedTileIdsDifferFromActualTileIds,
}
