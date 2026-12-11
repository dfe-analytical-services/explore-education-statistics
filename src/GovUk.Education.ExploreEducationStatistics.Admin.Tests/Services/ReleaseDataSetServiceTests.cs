#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class ReleaseDataSetServiceTests
{
    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task Delete()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseSubject.ReleaseVersionId, releaseSubject.SubjectId))
            .Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(statisticsDbContext, footnoteRepository: footnoteRepository.Object);

            await service.Delete(
                releaseVersionId: releaseSubject.ReleaseVersionId,
                subjectId: releaseSubject.SubjectId
            );

            MockUtils.VerifyAllMocks(footnoteRepository);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.ReleaseSubject.ToList());

            var subjects = statisticsDbContext.Subject.IgnoreQueryFilters().ToList();
            Assert.Single(subjects);
            Assert.Equal(subject.Id, subjects[0].Id);
            Assert.True(subjects[0].SoftDeleted);
        }
    }

    [Fact]
    public async Task Delete_FootnoteDeletionFails_KeepsReleaseSubject()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseSubject.ReleaseVersionId, releaseSubject.SubjectId))
            .ThrowsAsync(new Exception("Footnote deletion failed"));

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(statisticsDbContext, footnoteRepository: footnoteRepository.Object);

            await Assert.ThrowsAsync<Exception>(() =>
                service.Delete(releaseVersionId: releaseSubject.ReleaseVersionId, subjectId: releaseSubject.SubjectId)
            );
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var remainingReleaseSubject = Assert.Single(statisticsDbContext.ReleaseSubject);
            Assert.Equal(releaseSubject.SubjectId, remainingReleaseSubject.SubjectId);
        }
    }

    [Fact]
    public async Task Delete_NonOrphanedSubject()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject1 = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var releaseSubject2 = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject1, releaseSubject2);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseSubject2.ReleaseVersionId, releaseSubject2.SubjectId))
            .Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(statisticsDbContext, footnoteRepository: footnoteRepository.Object);

            await service.Delete(
                releaseVersionId: releaseSubject2.ReleaseVersionId,
                subjectId: releaseSubject2.SubjectId
            );

            MockUtils.VerifyAllMocks(footnoteRepository);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var releaseSubjects = statisticsDbContext.ReleaseSubject.ToList();
            Assert.Single(releaseSubjects);
            Assert.Equal(releaseSubject1.ReleaseVersionId, releaseSubjects[0].ReleaseVersionId);
            Assert.Equal(subject.Id, releaseSubjects[0].SubjectId);

            var subjects = statisticsDbContext.Subject.ToList();
            Assert.Single(subjects);
            Assert.Equal(subject.Id, subjects[0].Id);
        }
    }

    [Fact]
    public async Task Delete_SoftDeleteFalse()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseSubject.ReleaseVersionId, releaseSubject.SubjectId))
            .Returns(Task.CompletedTask);

        var dataSet = new Mock<IStorageDataSet>(MockBehavior.Strict);

        dataSet.Setup(mock => mock.Delete(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(MockBehavior.Strict);

        storageDataSetResolver
            .Setup(mock => mock.TryResolve(subject.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet.Object);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(
                statisticsDbContext,
                footnoteRepository: footnoteRepository.Object,
                storageDataSetResolver: storageDataSetResolver.Object
            );

            await service.Delete(
                releaseVersionId: releaseSubject.ReleaseVersionId,
                subjectId: releaseSubject.SubjectId,
                softDeleteOrphanedDataSet: false
            );

            MockUtils.VerifyAllMocks(footnoteRepository, dataSet, storageDataSetResolver);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.ReleaseSubject.ToList());
            Assert.Empty(statisticsDbContext.Subject.IgnoreQueryFilters().ToList());
        }
    }

    [Fact]
    public async Task Delete_SoftDeleteFalse_DataSetNotResolved()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseSubject.ReleaseVersionId, releaseSubject.SubjectId))
            .Returns(Task.CompletedTask);

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(MockBehavior.Strict);

        storageDataSetResolver
            .Setup(mock => mock.TryResolve(subject.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IStorageDataSet?)null);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(
                statisticsDbContext,
                footnoteRepository: footnoteRepository.Object,
                storageDataSetResolver: storageDataSetResolver.Object
            );

            await service.Delete(
                releaseVersionId: releaseSubject.ReleaseVersionId,
                subjectId: releaseSubject.SubjectId,
                softDeleteOrphanedDataSet: false
            );

            MockUtils.VerifyAllMocks(footnoteRepository, storageDataSetResolver);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.ReleaseSubject.ToList());
            Assert.Empty(statisticsDbContext.Subject.IgnoreQueryFilters().ToList());
        }
    }

    [Fact]
    public async Task Delete_NotFound()
    {
        var subject = _fixture.DefaultSubject().Generate();

        var releaseSubject = new ReleaseSubject
        {
            ReleaseVersion = _fixture.DefaultStatsReleaseVersion(),
            Subject = subject,
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            await statisticsDbContext.Subject.AddRangeAsync(subject);
            await statisticsDbContext.ReleaseSubject.AddRangeAsync(releaseSubject);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(statisticsDbContext, footnoteRepository: footnoteRepository.Object);

            // Try to delete non-existing ReleaseSubject
            await service.Delete(releaseVersionId: Guid.NewGuid(), subjectId: Guid.NewGuid());

            MockUtils.VerifyAllMocks(footnoteRepository);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            // Check that other ReleaseSubject has not been deleted
            var releaseSubjects = statisticsDbContext.ReleaseSubject.ToList();
            Assert.Single(releaseSubjects);
            Assert.Equal(subject.Id, releaseSubjects[0].SubjectId);

            var subjects = statisticsDbContext.Subject.ToList();
            Assert.Single(subjects);
            Assert.Equal(subject.Id, subjects[0].Id);
        }
    }

    [Fact]
    public async Task DeleteAll()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject1 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var releaseSubject2 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject1, releaseSubject2);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseVersion.Id, releaseSubject1.SubjectId))
            .Returns(Task.CompletedTask);
        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseVersion.Id, releaseSubject2.SubjectId))
            .Returns(Task.CompletedTask);

        var dataSet1 = new Mock<IStorageDataSet>(MockBehavior.Strict);
        var dataSet2 = new Mock<IStorageDataSet>(MockBehavior.Strict);

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(MockBehavior.Strict);

        storageDataSetResolver
            .Setup(mock => mock.TryResolve(releaseSubject1.SubjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet1.Object);
        storageDataSetResolver
            .Setup(mock => mock.TryResolve(releaseSubject2.SubjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet2.Object);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(
                statisticsDbContext,
                footnoteRepository: footnoteRepository.Object,
                storageDataSetResolver: storageDataSetResolver.Object
            );

            var dataSets = await service.ResolveAll(releaseVersion.Id);

            await service.DeleteAll(releaseVersionId: releaseVersion.Id, dataSets: dataSets);

            MockUtils.VerifyAllMocks(footnoteRepository, dataSet1, dataSet2, storageDataSetResolver);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.ReleaseSubject.ToList());
            var subjects = statisticsDbContext.Subject.IgnoreQueryFilters().ToList();
            Assert.Equal(2, subjects.Count);
            Assert.All(subjects, subject => Assert.True(subject.SoftDeleted));
        }
    }

    [Fact]
    public async Task DeleteAll_FootnoteDeletionFails_KeepsReleaseSubjects()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject1 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var releaseSubject2 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject1, releaseSubject2);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseVersion.Id, It.IsAny<Guid>()))
            .ThrowsAsync(new Exception("Footnote deletion failed"));

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(statisticsDbContext, footnoteRepository: footnoteRepository.Object);

            await Assert.ThrowsAsync<Exception>(() =>
                service.DeleteAll(
                    releaseVersionId: releaseVersion.Id,
                    dataSets: new Dictionary<Guid, IStorageDataSet>()
                )
            );
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Equal(
                SetOf(releaseSubject1.SubjectId, releaseSubject2.SubjectId),
                statisticsDbContext.ReleaseSubject.Select(releaseSubject => releaseSubject.SubjectId).ToHashSet()
            );
        }
    }

    [Fact]
    public async Task DeleteAll_SoftDeleteFalse()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject1 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var releaseSubject2 = new ReleaseSubject
        {
            ReleaseVersion = releaseVersion,
            Subject = _fixture.DefaultSubject(),
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject1, releaseSubject2);
            await statisticsDbContext.SaveChangesAsync();
        }

        var footnoteRepository = new Mock<IFootnoteRepository>(MockBehavior.Strict);

        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseVersion.Id, releaseSubject1.SubjectId))
            .Returns(Task.CompletedTask);
        footnoteRepository
            .Setup(mock => mock.DeleteFootnotesBySubject(releaseVersion.Id, releaseSubject2.SubjectId))
            .Returns(Task.CompletedTask);

        var dataSet1 = new Mock<IStorageDataSet>(MockBehavior.Strict);
        var dataSet2 = new Mock<IStorageDataSet>(MockBehavior.Strict);

        dataSet1.Setup(mock => mock.Delete(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        dataSet2.Setup(mock => mock.Delete(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(MockBehavior.Strict);

        storageDataSetResolver
            .Setup(mock => mock.TryResolve(releaseSubject1.SubjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet1.Object);
        storageDataSetResolver
            .Setup(mock => mock.TryResolve(releaseSubject2.SubjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet2.Object);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = BuildService(
                statisticsDbContext,
                footnoteRepository: footnoteRepository.Object,
                storageDataSetResolver: storageDataSetResolver.Object
            );

            var dataSets = await service.ResolveAll(releaseVersion.Id);

            await service.DeleteAll(
                releaseVersionId: releaseVersion.Id,
                dataSets: dataSets,
                softDeleteOrphanedDataSets: false
            );

            MockUtils.VerifyAllMocks(footnoteRepository, dataSet1, dataSet2, storageDataSetResolver);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.ReleaseSubject.ToList());
            Assert.Empty(statisticsDbContext.Subject.IgnoreQueryFilters().ToList());
        }
    }

    private static ReleaseDataSetService BuildService(
        StatisticsDbContext statisticsDbContext,
        IFootnoteRepository? footnoteRepository = null,
        IStorageDataSetResolver? storageDataSetResolver = null
    )
    {
        return new ReleaseDataSetService(
            statisticsDbContext,
            footnoteRepository ?? Mock.Of<IFootnoteRepository>(MockBehavior.Strict),
            storageDataSetResolver ?? Mock.Of<IStorageDataSetResolver>(MockBehavior.Strict)
        );
    }
}
