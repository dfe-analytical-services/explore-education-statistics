using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Publisher.Model;
using Moq;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.MockBuilders;

public class ReleasePublishingStatusRepositoryMockBuilder
{
    private readonly Mock<IReleasePublishingStatusRepository> _mock = new(MockBehavior.Strict);

    private ReleasePublishingStatus[] _statuses = [];

    public IReleasePublishingStatusRepository Build()
    {
        _mock
            .Setup(m => m.GetAllByOverallStage(It.IsAny<Guid>(), It.IsAny<ReleasePublishingStatusOverallStage[]>()))
            .ReturnsAsync(_statuses);

        return _mock.Object;
    }

    public ReleasePublishingStatusRepositoryMockBuilder WhereHasStatuses(ReleasePublishingStatus[] statuses)
    {
        _statuses = statuses;
        return this;
    }
}
