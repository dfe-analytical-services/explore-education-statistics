#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Security.SecurityPolicies;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.PermissionTestUtils;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class RolloverDataFileServicePermissionTests
{
    private readonly ReleaseVersion _releaseVersion = new DataFixture()
        .DefaultReleaseVersion()
        .WithRelease(new DataFixture().DefaultRelease());

    [Fact]
    public async Task ConfirmDataFileUnchanged()
    {
        await using var contentDbContext = DbUtils.InMemoryApplicationDbContext();
        contentDbContext.ReleaseVersions.Add(_releaseVersion);
        await contentDbContext.SaveChangesAsync();

        await PolicyCheckBuilder<SecurityPolicies>()
            .SetupResourceCheckToFail(_releaseVersion, CanUpdateSpecificReleaseVersion)
            .AssertForbidden(userService =>
            {
                var service = new RolloverDataFileService(
                    contentDbContext,
                    Mock.Of<IReleaseFileService>(MockBehavior.Strict),
                    Mock.Of<IRolloverReviewService>(MockBehavior.Strict),
                    Mock.Of<IRolloverDependentsService>(MockBehavior.Strict),
                    userService.Object
                );

                return service.ConfirmDataFileUnchanged(releaseVersionId: _releaseVersion.Id, fileId: Guid.NewGuid());
            });
    }
}
