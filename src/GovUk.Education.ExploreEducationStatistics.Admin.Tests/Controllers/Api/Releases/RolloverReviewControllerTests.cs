using GovUk.Education.ExploreEducationStatistics.Admin.Controllers.Api.Releases;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static Moq.MockBehavior;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Controllers.Api.Releases;

public class RolloverReviewControllerTests
{
    private readonly Guid _releaseVersionId = Guid.NewGuid();

    [Fact]
    public async Task GetRolloverReviewSummary()
    {
        var summary = new RolloverReviewSummaryViewModel
        {
            DataFilesNeedingReview = 1,
            DataBlocks = new RolloverDependentsReviewSummaryViewModel
            {
                AwaitingDataFile = 2,
                DataFilesAwaited = 1,
                ReadyToValidate = 3,
            },
            Footnotes = new RolloverDependentsReviewSummaryViewModel
            {
                AwaitingDataFile = 0,
                DataFilesAwaited = 0,
                ReadyToValidate = 4,
            },
            Checklist = new RolloverChecklistSummaryViewModel
            {
                DataFilesNotUpdated = 2,
                DataBlocksNeedingReview = 5,
                FootnotesNeedingReview = 4,
                AllResolved = false,
            },
        };

        var rolloverReviewSummaryService = new Mock<IRolloverReviewSummaryService>(Strict);

        rolloverReviewSummaryService.Setup(s => s.GetSummary(_releaseVersionId)).ReturnsAsync(summary);

        var controller = BuildController(rolloverReviewSummaryService: rolloverReviewSummaryService.Object);

        var result = await controller.GetRolloverReviewSummary(_releaseVersionId);

        VerifyAllMocks(rolloverReviewSummaryService);

        Assert.Equal(summary, result.AssertOkResult());
    }

    [Fact]
    public async Task ConfirmDataFileUnchanged_Success_ReturnsNoContent()
    {
        // Arrange
        var fileId = Guid.NewGuid();

        var rolloverDataFileService = new Mock<IRolloverDataFileService>(Strict);

        rolloverDataFileService
            .Setup(mock => mock.ConfirmDataFileUnchanged(_releaseVersionId, fileId))
            .ReturnsAsync(Unit.Instance);

        var controller = BuildController(rolloverDataFileService: rolloverDataFileService.Object);

        // Act
        var response = await controller.ConfirmDataFileUnchanged(_releaseVersionId, fileId);

        // Assert
        VerifyAllMocks(rolloverDataFileService);
        response.AssertNoContent();
    }

    private static RolloverReviewController BuildController(
        IRolloverReviewSummaryService? rolloverReviewSummaryService = null,
        IRolloverDataFileService? rolloverDataFileService = null
    ) =>
        new(
            rolloverReviewSummaryService ?? Mock.Of<IRolloverReviewSummaryService>(Strict),
            rolloverDataFileService ?? Mock.Of<IRolloverDataFileService>(Strict)
        );
}
