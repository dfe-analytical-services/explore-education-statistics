#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Public.Data;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Public.Data;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.MethodologyApprovalStatus;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;
using Release = GovUk.Education.ExploreEducationStatistics.Content.Model.Release;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;
using Unit = GovUk.Education.ExploreEducationStatistics.Common.Model.Unit;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class ReleaseChecklistServiceTests
{
    private readonly DataFixture _dataFixture = new();

    [Theory]
    [InlineData(DataSetVersionStatus.Mapping)]
    [InlineData(DataSetVersionStatus.Finalising)]
    public async Task GetChecklist_AllErrors(DataSetVersionStatus mappingStatus)
    {
        Release release = _dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication());

        var originalReleaseVersion = new ReleaseVersion
        {
            Release = release,
            Version = 0,
            Created = DateTime.UtcNow.AddMonths(-2),
            Updates =
            [
                new Update { Reason = "Original release note", Created = DateTime.UtcNow.AddMonths(-2).AddDays(1) },
            ],
        };

        var releaseVersion = new ReleaseVersion
        {
            Release = release,
            PreviousVersion = originalReleaseVersion,
            Version = 1,
            Created = DateTime.UtcNow.AddMonths(-1),
            GenericContent =
            [
                new ContentSection { Type = ContentSectionType.Generic, Content = [] },
                new ContentSection
                {
                    Type = ContentSectionType.Generic,
                    Content =
                    [
                        new HtmlBlock { Body = "<p>Test</p>" },
                        new DataBlockVersionLink(),
                        new HtmlBlock { Body = "" },
                    ],
                },
            ],
            RelatedDashboardsSection = new ContentSection
            {
                Type = ContentSectionType.RelatedDashboards,
                Content = [new HtmlBlock { Body = "" }],
            },
            SummarySection = new ContentSection
            {
                Type = ContentSectionType.ReleaseSummary,
                Content = [new HtmlBlock { Body = "" }],
            },
            WarningSection = new ContentSection
            {
                Type = ContentSectionType.Warning,
                Content = [new HtmlBlock { Body = "" }],
            },
            Updates =
            [
                new Update { Reason = "Original release note", Created = DateTime.UtcNow.AddMonths(-2).AddDays(1) },
            ],
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.ReleaseVersions.AddRange(releaseVersion);
            await context.SaveChangesAsync();
        }

        var dataImportService = new Mock<IDataImportService>(MockBehavior.Strict);
        var dataGuidanceService = new Mock<IDataGuidanceService>(MockBehavior.Strict);
        var methodologyVersionRepository = new Mock<IMethodologyVersionRepository>(MockBehavior.Strict);
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>(MockBehavior.Strict);
        var dataSetVersionService = new Mock<IDataSetVersionService>(MockBehavior.Strict);

        await using (var context = InMemoryContentDbContext(contextId))
        {
            methodologyVersionRepository
                .Setup(mock => mock.GetLatestVersionByPublication(releaseVersion.Release.PublicationId))
                .ReturnsAsync([]);

            releaseDataFileRepository.Setup(r => r.ListDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([new()]);

            dataImportService.Setup(s => s.HasIncompleteUploadsOrImports(releaseVersion.Id)).ReturnsAsync(true);

            dataGuidanceService
                .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(ValidationActionResult(PublicDataGuidanceRequired));

            List<DataSetVersionStatusSummary> dataSetVersionStatusSummaries =
            [
                new(Id: Guid.NewGuid(), Title: "Data set 1", Status: DataSetVersionStatus.Cancelled),
                new(Id: Guid.NewGuid(), Title: "Data set 2", Status: mappingStatus),
                new(Id: Guid.NewGuid(), Title: "Data set 3", Status: DataSetVersionStatus.Processing),
                new(Id: Guid.NewGuid(), Title: "Data set 4", Status: DataSetVersionStatus.Failed),
            ];

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(dataSetVersionStatusSummaries);

            var service = BuildReleaseChecklistService(
                context,
                releaseDataFileRepository: releaseDataFileRepository.Object,
                dataImportService: dataImportService.Object,
                dataGuidanceService: dataGuidanceService.Object,
                methodologyVersionRepository: methodologyVersionRepository.Object,
                dataSetVersionService: dataSetVersionService.Object
            );

            var result = await service.GetChecklist(releaseVersion.Id);

            MockUtils.VerifyAllMocks(
                dataImportService,
                dataGuidanceService,
                methodologyVersionRepository,
                releaseDataFileRepository,
                dataSetVersionService
            );

            var checklist = result.AssertRight();

            Assert.False(checklist.Valid);

            var errors = checklist.Errors.Select(error => error.Code).ToList();

            Assert.Equal(14, errors.Count);
            Assert.Equal(DataFileImportsMustBeCompleted, errors[0]);
            Assert.Equal(DataFileReplacementsMustBeCompleted, errors[1]);
            Assert.Equal(PublicDataGuidanceRequired, errors[2]);
            Assert.Equal(ReleaseNoteRequired, errors[3]);
            Assert.Equal(SummarySectionContainsEmptyHtmlBlock, errors[4]);
            Assert.Equal(EmptyContentSectionExists, errors[5]);
            Assert.Equal(GenericSectionsContainEmptyHtmlBlock, errors[6]);
            Assert.Equal(ReleaseMustContainKeyStatOrNonEmptyHeadlineBlock, errors[7]);
            Assert.Equal(RelatedDashboardsSectionContainsEmptyHtmlBlock, errors[8]);
            Assert.Equal(WarningSectionContainsEmptyHtmlBlock, errors[9]);
            Assert.Equal(PublicApiDataSetImportsMustBeCompleted, errors[10]);
            Assert.Equal(PublicApiDataSetCancellationsMustBeResolved, errors[11]);
            Assert.Equal(PublicApiDataSetFailuresMustBeResolved, errors[12]);
            Assert.Equal(PublicApiDataSetMappingsMustBeCompleted, errors[13]);
        }
    }

    [Fact]
    public async Task GetChecklist_AllWarningsWithNoDataFiles()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
            .WithNextReleaseDate(null)
            .WithGenericContent(DefaultContentSections())
            .WithPreReleaseAccessList(string.Empty);

        releaseVersion.Content.Add(
            new ContentSection
            {
                Type = ContentSectionType.ReleaseSummary,
                Content = [new HtmlBlock { Body = "Not empty" }],
            }
        );

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.ReleaseVersions.Add(releaseVersion);
            await context.SaveChangesAsync();
        }

        var dataGuidanceService = new Mock<IDataGuidanceService>(MockBehavior.Strict);
        var methodologyVersionRepository = new Mock<IMethodologyVersionRepository>(MockBehavior.Strict);
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>(MockBehavior.Strict);
        var dataSetVersionService = new Mock<IDataSetVersionService>(MockBehavior.Strict);
        var releasePublishingValidator = new Mock<IReleasePublishingValidator>(MockBehavior.Strict);

        await using (var context = InMemoryContentDbContext(contextId))
        {
            methodologyVersionRepository
                .Setup(mock => mock.GetLatestVersionByPublication(releaseVersion.Release.PublicationId))
                .ReturnsAsync([]);

            releaseDataFileRepository.Setup(r => r.ListDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            dataGuidanceService
                .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(ValidationActionResult(PublicDataGuidanceRequired));

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([]);

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([]);

            releasePublishingValidator
                .Setup(mock =>
                    mock.IsMissingUpdatedApiDataSet(
                        It.IsAny<ReleaseVersion>(),
                        It.IsAny<IList<Content.Model.File>>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(false);

            var service = BuildReleaseChecklistService(
                context,
                releaseDataFileRepository: releaseDataFileRepository.Object,
                methodologyVersionRepository: methodologyVersionRepository.Object,
                dataGuidanceService: dataGuidanceService.Object,
                dataSetVersionService: dataSetVersionService.Object,
                releasePublishingValidator: releasePublishingValidator.Object
            );

            var result = await service.GetChecklist(releaseVersion.Id);

            MockUtils.VerifyAllMocks(
                dataGuidanceService,
                methodologyVersionRepository,
                releaseDataFileRepository,
                dataSetVersionService
            );

            var checklist = result.AssertRight();

            Assert.False(checklist.Valid);

            Assert.Equal(6, checklist.Warnings.Count);
            Assert.Equal(NoMethodology, checklist.Warnings[0].Code);
            Assert.Equal(NoNextReleaseDate, checklist.Warnings[1].Code);
            Assert.Equal(NoDataFiles, checklist.Warnings[2].Code);
            Assert.Equal(NoPublicPreReleaseAccessList, checklist.Warnings[3].Code);
            Assert.Equal(UnresolvedComments, checklist.Warnings[4].Code);
            Assert.Equal(ReleaseSummarySectionContainsHtmlBlock, checklist.Warnings[5].Code);
        }
    }

    [Fact]
    public async Task GetChecklist_AllWarningsWithDataFiles()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
            .WithNextReleaseDate(null)
            .WithGenericContent(DefaultContentSections())
            .WithPreReleaseAccessList(string.Empty);

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.ReleaseVersions.Add(releaseVersion);
            await context.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);
        var dataGuidanceService = new Mock<IDataGuidanceService>(MockBehavior.Strict);
        var methodologyVersionRepository = new Mock<IMethodologyVersionRepository>(MockBehavior.Strict);
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>(MockBehavior.Strict);
        var dataSetVersionService = new Mock<IDataSetVersionService>(MockBehavior.Strict);
        var releasePublishingValidator = new Mock<IReleasePublishingValidator>(MockBehavior.Strict);

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var subject = new Subject { Id = Guid.NewGuid() };

            var otherSubject = new Subject { Id = Guid.NewGuid() };

            methodologyVersionRepository
                .Setup(mock => mock.GetLatestVersionByPublication(releaseVersion.Release.PublicationId))
                .ReturnsAsync([]);

            releaseDataFileRepository
                .Setup(r => r.ListDataFiles(releaseVersion.Id))
                .ReturnsAsync([
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Filename = "test-file-1.csv",
                        Type = FileType.Data,
                        SubjectId = subject.Id,
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Filename = "test-file-2.csv",
                        Type = FileType.Data,
                        SubjectId = otherSubject.Id,
                    },
                ]);

            dataGuidanceService
                .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(ValidationActionResult(PublicDataGuidanceRequired));

            footnoteRepository.Setup(r => r.GetSubjectsWithNoFootnotes(releaseVersion.Id)).ReturnsAsync([subject]);

            releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([]);

            releasePublishingValidator
                .Setup(mock =>
                    mock.IsMissingUpdatedApiDataSet(
                        It.IsAny<ReleaseVersion>(),
                        It.IsAny<IList<Content.Model.File>>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(true);

            var service = BuildReleaseChecklistService(
                context,
                releaseDataFileRepository: releaseDataFileRepository.Object,
                methodologyVersionRepository: methodologyVersionRepository.Object,
                dataGuidanceService: dataGuidanceService.Object,
                footnoteRepository: footnoteRepository.Object,
                dataSetVersionService: dataSetVersionService.Object,
                releasePublishingValidator: releasePublishingValidator.Object
            );

            var result = await service.GetChecklist(releaseVersion.Id);

            MockUtils.VerifyAllMocks(
                footnoteRepository,
                dataGuidanceService,
                methodologyVersionRepository,
                releaseDataFileRepository,
                dataSetVersionService,
                releasePublishingValidator
            );

            var checklist = result.AssertRight();

            Assert.False(checklist.Valid);

            Assert.Equal(7, checklist.Warnings.Count);
            Assert.Equal(NoMethodology, checklist.Warnings[0].Code);
            Assert.Equal(NoNextReleaseDate, checklist.Warnings[1].Code);

            var noFootnotesWarning = Assert.IsType<NoFootnotesOnSubjectsWarning>(checklist.Warnings[2]);
            Assert.Equal(NoFootnotesOnSubjects, noFootnotesWarning.Code);
            Assert.Equal(1, noFootnotesWarning.TotalSubjects);

            Assert.Equal(NoFeaturedTables, checklist.Warnings[3].Code);
            Assert.Equal(NoPublicPreReleaseAccessList, checklist.Warnings[4].Code);
            Assert.Equal(UnresolvedComments, checklist.Warnings[5].Code);
            Assert.Equal(MissingUpdatedApiDataSet, checklist.Warnings[6].Code);
        }
    }

    [Fact]
    public async Task GetChecklist_AllWarningsWithUnapprovedMethodology()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
            .WithNextReleaseDate(null)
            .WithGenericContent(DefaultContentSections())
            .WithPreReleaseAccessList(string.Empty);

        var methodologyVersion = new MethodologyVersion { Status = Draft };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.ReleaseVersions.Add(releaseVersion);
            await context.SaveChangesAsync();
        }

        var dataGuidanceService = new Mock<IDataGuidanceService>(MockBehavior.Strict);
        var methodologyVersionRepository = new Mock<IMethodologyVersionRepository>(MockBehavior.Strict);
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>(MockBehavior.Strict);
        var dataSetVersionService = new Mock<IDataSetVersionService>(MockBehavior.Strict);
        var releasePublishingValidator = new Mock<IReleasePublishingValidator>(MockBehavior.Strict);

        await using (var context = InMemoryContentDbContext(contextId))
        {
            methodologyVersionRepository
                .Setup(mock => mock.GetLatestVersionByPublication(releaseVersion.Release.PublicationId))
                .ReturnsAsync(AsList(methodologyVersion));

            releaseDataFileRepository.Setup(r => r.ListDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            dataGuidanceService
                .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(ValidationActionResult(PublicDataGuidanceRequired));

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([]);

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([]);

            releasePublishingValidator
                .Setup(mock =>
                    mock.IsMissingUpdatedApiDataSet(
                        It.IsAny<ReleaseVersion>(),
                        It.IsAny<IList<Content.Model.File>>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .ReturnsAsync(true);

            var service = BuildReleaseChecklistService(
                context,
                releaseDataFileRepository: releaseDataFileRepository.Object,
                methodologyVersionRepository: methodologyVersionRepository.Object,
                dataGuidanceService: dataGuidanceService.Object,
                dataSetVersionService: dataSetVersionService.Object,
                releasePublishingValidator: releasePublishingValidator.Object
            );

            var result = await service.GetChecklist(releaseVersion.Id);

            MockUtils.VerifyAllMocks(
                dataGuidanceService,
                methodologyVersionRepository,
                releaseDataFileRepository,
                dataGuidanceService,
                dataSetVersionService
            );

            var checklist = result.AssertRight();

            Assert.False(checklist.Valid);

            Assert.Equal(6, checklist.Warnings.Count);

            var methodologyMustBeApprovedError = Assert.IsType<MethodologyNotApprovedWarning>(checklist.Warnings[0]);
            Assert.Equal(MethodologyNotApproved, methodologyMustBeApprovedError.Code);
            Assert.Equal(methodologyVersion.Id, methodologyMustBeApprovedError.MethodologyId);

            Assert.Equal(NoNextReleaseDate, checklist.Warnings[1].Code);
            Assert.Equal(NoDataFiles, checklist.Warnings[2].Code);
            Assert.Equal(NoPublicPreReleaseAccessList, checklist.Warnings[3].Code);
            Assert.Equal(UnresolvedComments, checklist.Warnings[4].Code);
            Assert.Equal(MissingUpdatedApiDataSet, checklist.Warnings[5].Code);
        }
    }

    [Fact]
    public async Task GetChecklist_FullyValid()
    {
        Release release = _dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication());

        var methodologyVersion = new MethodologyVersion { Status = Approved };

        var originalReleaseVersion = new ReleaseVersion
        {
            Release = release,
            Version = 0,
            Created = DateTime.UtcNow.AddMonths(-2),
        };

        var dataBlockVersionId = Guid.NewGuid();

        var releaseVersion = new ReleaseVersion
        {
            Release = release,
            PreviousVersion = originalReleaseVersion,
            Version = 1,
            Created = DateTime.UtcNow.AddMonths(-1),
            DataGuidance = "Test guidance",
            PreReleaseAccessList = "Test access list",
            GenericContent =
            [
                new ContentSection
                {
                    Type = ContentSectionType.Generic,
                    Content = [new HtmlBlock { Body = "<p>test</p>" }],
                },
                new ContentSection
                {
                    Type = ContentSectionType.Generic,
                    Content =
                    [
                        new DataBlockVersionLink { Id = dataBlockVersionId, DataBlockVersionId = dataBlockVersionId },
                    ],
                },
            ],
            HeadlinesSection = new ContentSection
            {
                Type = ContentSectionType.Headlines,
                Content = [new HtmlBlock { Body = "Not empty" }],
            },
            RelatedDashboardsSection = new ContentSection
            {
                Type = ContentSectionType.RelatedDashboards,
                Content = [new HtmlBlock { Body = "Not empty" }],
            },
            SummarySection = new ContentSection { Type = ContentSectionType.ReleaseSummary, Content = [] },
            WarningSection = new ContentSection
            {
                Type = ContentSectionType.Warning,
                Content = [new HtmlBlock { Body = "Not empty" }],
            },
            NextReleaseDate = new PartialDate { Month = "12", Year = "2021" },
            Updates =
            [
                new()
                {
                    Reason = "Test reason 2",
                    // To avoid checklist error, this amendment requires an Update
                    // created after release.Created
                    Created = DateTime.UtcNow,
                },
            ],
        };

        var featuredTable = new FeaturedTable
        {
            DataBlockVersionId = dataBlockVersionId,
            ReleaseVersion = releaseVersion,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.ReleaseVersions.AddRange(originalReleaseVersion, releaseVersion);
            context.FeaturedTables.AddRange(featuredTable);
            await context.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>();
        var dataGuidanceService = new Mock<IDataGuidanceService>(MockBehavior.Strict);
        var methodologyVersionRepository = new Mock<IMethodologyVersionRepository>(MockBehavior.Strict);
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>(MockBehavior.Strict);
        var dataSetVersionService = new Mock<IDataSetVersionService>(MockBehavior.Strict);

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var subject = new Subject { Id = Guid.NewGuid() };

            methodologyVersionRepository
                .Setup(mock => mock.GetLatestVersionByPublication(releaseVersion.Release.PublicationId))
                .ReturnsAsync(ListOf(methodologyVersion));

            releaseDataFileRepository
                .Setup(r => r.ListDataFiles(releaseVersion.Id))
                .ReturnsAsync([
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Filename = "test-file-1.csv",
                        Type = FileType.Data,
                        SubjectId = subject.Id,
                    },
                ]);

            releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([]);

            dataGuidanceService
                .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync(Unit.Instance);

            footnoteRepository.Setup(r => r.GetSubjectsWithNoFootnotes(releaseVersion.Id)).ReturnsAsync([]);

            dataSetVersionService
                .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
                .ReturnsAsync([
                    .. new[]
                    {
                        DataSetVersionStatus.Draft,
                        DataSetVersionStatus.Withdrawn,
                        DataSetVersionStatus.Published,
                        DataSetVersionStatus.Deprecated,
                    }.Select(status => new DataSetVersionStatusSummary(Id: Guid.NewGuid(), Title: "", Status: status)),
                ]);

            var service = BuildReleaseChecklistService(
                context,
                dataGuidanceService: dataGuidanceService.Object,
                releaseDataFileRepository: releaseDataFileRepository.Object,
                methodologyVersionRepository: methodologyVersionRepository.Object,
                footnoteRepository: footnoteRepository.Object,
                dataSetVersionService: dataSetVersionService.Object
            );
            var result = await service.GetChecklist(releaseVersion.Id);

            var checklist = result.AssertRight();

            Assert.Empty(checklist.Errors);
            Assert.Empty(checklist.Warnings);
            Assert.True(checklist.Valid);
        }

        MockUtils.VerifyAllMocks(
            footnoteRepository,
            dataGuidanceService,
            methodologyVersionRepository,
            releaseDataFileRepository,
            dataSetVersionService
        );
    }

    [Fact]
    public async Task GetErrors_Rollover_AppendsAnErrorForEachItemTypeWithReviewItemsLeft()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithRolloverSourceRelease(_dataFixture.DefaultRelease()));

        RolloverReviewItem[] reviewItems =
        [
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, RolloverReviewStatus.MappingConfirmed),
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataBlock, RolloverReviewStatus.NeedsReview),
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.Footnote, RolloverReviewStatus.NeedsReview),
        ];

        var errorCodes = await GetErrorCodes(releaseVersion, reviewItems);

        Assert.Equal(
            [RolloverDataFilesRequireReview, RolloverDataBlocksRequireReview, RolloverFootnotesRequireReview],
            errorCodes.TakeLast(3)
        );
    }

    [Fact]
    public async Task GetErrors_RolloverWithOnlyValidatedDataBlocksAndFootnotesLeft_HasOnlyTheDataFilesError()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithRolloverSourceRelease(_dataFixture.DefaultRelease()));

        RolloverReviewItem[] reviewItems =
        [
            RolloverReviewItem(releaseVersion, RolloverReviewItemType.DataFile, RolloverReviewStatus.MappingConfirmed),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.DataBlock,
                RolloverReviewStatus.ValidatedUnchanged
            ),
            RolloverReviewItem(
                releaseVersion,
                RolloverReviewItemType.Footnote,
                RolloverReviewStatus.ValidatedWithChanges
            ),
        ];

        var errorCodes = await GetErrorCodes(releaseVersion, reviewItems);

        Assert.Contains(RolloverDataFilesRequireReview, errorCodes);
        Assert.DoesNotContain(RolloverDataBlocksRequireReview, errorCodes);
        Assert.DoesNotContain(RolloverFootnotesRequireReview, errorCodes);
    }

    [Fact]
    public async Task GetErrors_RolloverWithNoReviewItemsLeft_HasNoRolloverErrors()
    {
        ReleaseVersion releaseVersion = _dataFixture
            .DefaultReleaseVersion()
            .WithRelease(_dataFixture.DefaultRelease().WithRolloverSourceRelease(_dataFixture.DefaultRelease()));

        var errorCodes = await GetErrorCodes(releaseVersion, reviewItems: []);

        Assert.DoesNotContain(RolloverDataFilesRequireReview, errorCodes);
        Assert.DoesNotContain(RolloverDataBlocksRequireReview, errorCodes);
        Assert.DoesNotContain(RolloverFootnotesRequireReview, errorCodes);
    }

    [Fact]
    public async Task GetErrors_NotRollover_DoesNotCheckReviewItems()
    {
        ReleaseVersion releaseVersion = _dataFixture.DefaultReleaseVersion().WithRelease(_dataFixture.DefaultRelease());

        var rolloverReviewService = new Mock<IRolloverReviewService>(MockBehavior.Strict);

        await using var context = InMemoryContentDbContext();

        var errors = await BuildServiceForGetErrors(context, releaseVersion, rolloverReviewService.Object)
            .GetErrors(releaseVersion);

        Assert.DoesNotContain(errors, error => error.Code == RolloverDataFilesRequireReview);
    }

    [Fact]
    public async Task GetChecklist_NotFound()
    {
        await using var context = InMemoryContentDbContext();
        var service = BuildReleaseChecklistService(context);

        var result = await service.GetChecklist(releaseVersionId: Guid.NewGuid());

        result.AssertNotFound();
    }

    private List<ContentSection> DefaultContentSections()
    {
        return _dataFixture
            .DefaultContentSection()
            .ForIndex(0, s =>
                s.SetContentBlocks([
                    _dataFixture
                        .DefaultHtmlBlock()
                        .WithBody("<div></div>")
                        .WithComments([
                            new()
                            {
                                Id = Guid.NewGuid(),
                                Content = "Comment 1 Text",
                                Resolved = DateTime.UtcNow,
                            },
                            new() { Id = Guid.NewGuid(), Content = "Comment 2 Text" },
                        ]),
                ])
            )
            .GenerateList();
    }

    private static async Task<List<ValidationErrorMessages>> GetErrorCodes(
        ReleaseVersion releaseVersion,
        RolloverReviewItem[] reviewItems
    )
    {
        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryContentDbContext(contextId))
        {
            context.RolloverReviewItems.AddRange(reviewItems);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var errors = await BuildServiceForGetErrors(context, releaseVersion, new RolloverReviewService(context))
                .GetErrors(releaseVersion);

            return errors.Select(error => error.Code).ToList();
        }
    }

    private static ReleaseChecklistService BuildServiceForGetErrors(
        ContentDbContext context,
        ReleaseVersion releaseVersion,
        IRolloverReviewService rolloverReviewService
    )
    {
        var dataGuidanceService = new Mock<IDataGuidanceService>();
        var releaseDataFileRepository = new Mock<IReleaseDataFileRepository>();
        var dataSetVersionService = new Mock<IDataSetVersionService>();

        dataGuidanceService
            .Setup(s => s.ValidateForReleaseChecklist(releaseVersion.Id, CancellationToken.None))
            .ReturnsAsync(Unit.Instance);

        releaseDataFileRepository.Setup(r => r.ListReplacementDataFiles(releaseVersion.Id)).ReturnsAsync([]);

        dataSetVersionService
            .Setup(s => s.GetStatusesForReleaseVersion(releaseVersion.Id, CancellationToken.None))
            .ReturnsAsync([]);

        return BuildReleaseChecklistService(
            context,
            dataGuidanceService: dataGuidanceService.Object,
            releaseDataFileRepository: releaseDataFileRepository.Object,
            dataSetVersionService: dataSetVersionService.Object,
            rolloverReviewService: rolloverReviewService
        );
    }

    private static RolloverReviewItem RolloverReviewItem(
        ReleaseVersion releaseVersion,
        RolloverReviewItemType itemType,
        RolloverReviewStatus status
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReleaseVersionId = releaseVersion.Id,
            ItemType = itemType,
            ItemId = Guid.NewGuid(),
            Status = status,
        };

    private static ReleaseChecklistService BuildReleaseChecklistService(
        ContentDbContext contentDbContext,
        IDataImportService? dataImportService = null,
        IUserService? userService = null,
        IDataGuidanceService? dataGuidanceService = null,
        IReleaseDataFileRepository? releaseDataFileRepository = null,
        IMethodologyVersionRepository? methodologyVersionRepository = null,
        IFootnoteRepository? footnoteRepository = null,
        IDataBlockService? dataBlockService = null,
        IDataSetVersionService? dataSetVersionService = null,
        IReleasePublishingValidator? releasePublishingValidator = null,
        IRolloverReviewService? rolloverReviewService = null
    )
    {
        return new(
            contentDbContext,
            dataImportService ?? new Mock<IDataImportService>().Object,
            userService ?? MockUtils.AlwaysTrueUserService().Object,
            dataGuidanceService ?? new Mock<IDataGuidanceService>().Object,
            releaseDataFileRepository ?? new Mock<IReleaseDataFileRepository>().Object,
            methodologyVersionRepository ?? new Mock<IMethodologyVersionRepository>().Object,
            footnoteRepository ?? new Mock<IFootnoteRepository>().Object,
            dataBlockService ?? new Mock<IDataBlockService>().Object,
            dataSetVersionService ?? new Mock<IDataSetVersionService>().Object,
            releasePublishingValidator ?? new Mock<IReleasePublishingValidator>().Object,
            rolloverReviewService ?? new Mock<IRolloverReviewService>().Object
        );
    }
}
