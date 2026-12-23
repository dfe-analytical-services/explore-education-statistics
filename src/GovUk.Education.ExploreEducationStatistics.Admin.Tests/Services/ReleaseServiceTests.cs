#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.MockBuilders;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static Moq.MockBehavior;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public abstract class ReleaseServiceTests
{
    private readonly DataFixture _dataFixture = new();
    private readonly AdminEventRaiserMockBuilder _adminEventRaiser = new();
    private readonly OrganisationsValidatorMockBuilder _organisationsValidator = new();
    private readonly ReleaseSlugValidatorMockBuilder _releaseSlugValidator = new();
    private static readonly Guid UserId = Guid.NewGuid();

    public class CreateReleaseTests : ReleaseServiceTests
    {
        [Fact]
        public async Task NoTemplate()
        {
            Publication publication = _dataFixture.DefaultPublication();

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            Guid? newReleaseVersionId = null;

            var releaseVersionViewModel = new ReleaseVersionViewModel();
            var releaseVersionServiceMock = new Mock<IReleaseVersionService>(Strict);
            releaseVersionServiceMock
                .Setup(rvs => rvs.GetRelease(It.IsAny<Guid>()))
                .ReturnsAsync(releaseVersionViewModel)
                .Callback((Guid releaseVersionId) => newReleaseVersionId = releaseVersionId);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseService = BuildService(
                    contentDbContext: context,
                    releaseVersionService: releaseVersionServiceMock.Object
                );

                var result = await releaseService.CreateRelease(
                    new ReleaseCreateRequest
                    {
                        PublicationId = publication.Id,
                        Year = 2018,
                        TimePeriodCoverage = TimeIdentifier.AcademicYear,
                        Type = ReleaseType.OfficialStatistics,
                        Label = "initial",
                        PublishingOrganisations = [],
                    }
                );

                var viewModel = result.AssertRight();
                Assert.Equal(releaseVersionViewModel, viewModel);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.Release)
                    .Include(rv => rv.PublishingOrganisations)
                    .SingleAsync(rv => rv.Id == newReleaseVersionId);

                var actualRelease = actualReleaseVersion.Release;

                Assert.Equal(publication.Id, actualRelease.PublicationId);
                Assert.Equal(2018, actualRelease.Year);
                Assert.Equal(TimeIdentifier.AcademicYear, actualRelease.TimePeriodCoverage);
                Assert.Equal("2018-19-initial", actualRelease.Slug);

                Assert.Equal(ReleaseType.OfficialStatistics, actualReleaseVersion.Type);
                Assert.Equal(ReleaseApprovalStatus.Draft, actualReleaseVersion.ApprovalStatus);
                Assert.Equal(0, actualReleaseVersion.Version);

                Assert.Null(actualReleaseVersion.PreviousVersionId);
                Assert.Null(actualReleaseVersion.PublishScheduled);
                Assert.Null(actualReleaseVersion.Published);
                Assert.Null(actualReleaseVersion.NextReleaseDate);
                Assert.Null(actualReleaseVersion.NotifiedOn);
                Assert.False(actualReleaseVersion.NotifySubscribers);
                Assert.False(actualReleaseVersion.UpdatePublishedDisplayDate);
                Assert.Empty(actualReleaseVersion.PublishingOrganisations);
            }
        }

        [Fact]
        public async Task WithTemplate()
        {
            var dataBlockVersionLink1 = new DataBlockVersionLink
            {
                Id = Guid.NewGuid(),
                Order = 2,
                Comments =
                [
                    new Comment { Id = Guid.NewGuid(), Content = "Comment 1 Text" },
                    new Comment { Id = Guid.NewGuid(), Content = "Comment 2 Text" },
                ],
            };

            var dataBlockVersionLink2 = new DataBlockVersionLink { Id = Guid.NewGuid() };

            var templateReleaseVersion = new ReleaseVersion
            {
                Content = ListOf(
                    new ContentSection
                    {
                        Id = Guid.NewGuid(),
                        Heading = "Template heading index 0",
                        Type = ContentSectionType.Generic,
                        Order = 1,
                        Content =
                        [
                            new HtmlBlock
                            {
                                Id = Guid.NewGuid(),
                                Body = "<div></div>",
                                Order = 1,
                                Comments =
                                [
                                    new Comment { Id = Guid.NewGuid(), Content = "Comment 1 Text" },
                                    new Comment { Id = Guid.NewGuid(), Content = "Comment 2 Text" },
                                ],
                            },
                            dataBlockVersionLink1,
                            dataBlockVersionLink2,
                        ],
                    }
                ),
            };

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_dataFixture.DefaultRelease().WithVersions([templateReleaseVersion]).Generate(1));

            var contextId = Guid.NewGuid().ToString();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            Guid? newReleaseVersionId = null;

            var releaseVersionViewModel = new ReleaseVersionViewModel();
            var releaseVersionServiceMock = new Mock<IReleaseVersionService>(Strict);
            releaseVersionServiceMock
                .Setup(rvs => rvs.GetRelease(It.IsAny<Guid>()))
                .ReturnsAsync(releaseVersionViewModel)
                .Callback((Guid releaseVersionId) => newReleaseVersionId = releaseVersionId);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseService = BuildService(
                    contentDbContext: context,
                    releaseVersionService: releaseVersionServiceMock.Object
                );

                var result = await releaseService.CreateRelease(
                    new ReleaseCreateRequest
                    {
                        PublicationId = publication.Id,
                        TemplateReleaseId = templateReleaseVersion.Id,
                        Year = 2018,
                        TimePeriodCoverage = TimeIdentifier.AcademicYear,
                        Type = ReleaseType.OfficialStatistics,
                    }
                );

                var viewModel = result.AssertRight();
                Assert.Equal(releaseVersionViewModel, viewModel);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                // Do an in depth check of the saved release version
                var newReleaseVersion = await context
                    .ReleaseVersions.Include(releaseVersion => releaseVersion.Content)
                        .ThenInclude(section => section.Content)
                    .SingleAsync(rv => rv.Id == newReleaseVersionId);

                var contentSections = newReleaseVersion.GenericContent.ToList();
                Assert.Single(contentSections);
                Assert.Equal("Template heading index 0", contentSections[0].Heading);
                Assert.Single(contentSections);
                Assert.Equal(1, contentSections[0].Order);

                // Content should not be copied when created from a template.
                Assert.Empty(contentSections[0].Content);
                Assert.Empty(contentSections[0].Content.AsReadOnly());
                Assert.Equal(ContentSectionType.ReleaseSummary, newReleaseVersion.SummarySection!.Type);
                Assert.Equal(ContentSectionType.Headlines, newReleaseVersion.HeadlinesSection!.Type);
                Assert.Equal(
                    ContentSectionType.KeyStatisticsSecondary,
                    newReleaseVersion.KeyStatisticsSecondarySection!.Type
                );

                // Data Blocks should not be copied when created from a template.
                Assert.Equal(2, context.DataBlockVersionLinks.Count());
                Assert.Empty(
                    context.DataBlockVersionLinks.Where(dataBlock => dataBlock.ReleaseVersionId == newReleaseVersionId)
                );
            }
        }

        [Fact]
        public async Task GivenReleaseExists_ReleaseSlugIsValidated()
        {
            Publication publication = _dataFixture.DefaultPublication();

            using var context = InMemoryApplicationDbContext(Guid.NewGuid().ToString());
            context.Publications.Add(publication);
            await context.SaveChangesAsync();

            var releaseVersionService = new ReleaseVersionServiceMockBuilder().WhereGetReleaseVersionReturns();

            var sut = BuildService(contentDbContext: context, releaseVersionService: releaseVersionService.Build());

            var year = 2020;
            var timePeriodCoverage = TimeIdentifier.AcademicYear;
            var label = "initial";
            var request = new ReleaseCreateRequest
            {
                PublicationId = publication.Id,
                Year = year,
                TimePeriodCoverage = timePeriodCoverage,
                Label = label,
                Type = ReleaseType.OfficialStatistics,
            };

            // ACT
            await sut.CreateRelease(request);

            // ASSERT
            var expectedReleaseSlug = NamingUtils.CreateReleaseSlug(
                year: year,
                timePeriodCoverage: timePeriodCoverage,
                label: label
            );

            _releaseSlugValidator.Assert.ValidateNewSlugWasCalled(
                expectedNewReleaseSlug: expectedReleaseSlug,
                expectedPublicationId: publication.Id,
                expectedReleaseId: null
            );
        }

        [Fact]
        public async Task WhenPublishingOrganisationsHasValidationErrors_ReturnsValidationErrors()
        {
            Publication publication = _dataFixture.DefaultPublication();

            ErrorViewModel[] expectedValidationErrors =
            [
                new() { Message = "Validation error 1" },
                new() { Message = "Validation error 2" },
            ];

            _organisationsValidator.WhereHasValidationErrors(expectedValidationErrors);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var releaseService = BuildService(contentDbContext: context);

                var result = await releaseService.CreateRelease(
                    new ReleaseCreateRequest
                    {
                        PublicationId = publication.Id,
                        Type = ReleaseType.OfficialStatistics,
                        Year = 2020,
                        TimePeriodCoverage = TimeIdentifier.AcademicYear,
                        PublishingOrganisations = [Guid.NewGuid(), Guid.NewGuid()],
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var validationProblem = result.AssertBadRequestWithValidationProblem();
                validationProblem.AssertHasErrors(expectedValidationErrors.ToList());
            }
        }

        [Fact]
        public async Task WhenRequestHasPublishingOrganisations_SetsOrganisations()
        {
            var organisations = _dataFixture.DefaultOrganisation().GenerateArray(2);
            var organisationIds = organisations.Select(o => o.Id).ToArray();

            Publication publication = _dataFixture.DefaultPublication();

            _organisationsValidator.WhereHasOrganisations(organisations);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Organisations.AddRange(organisations);
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            Guid? newReleaseVersionId = null;

            var releaseVersionViewModel = new ReleaseVersionViewModel();
            var releaseVersionServiceMock = new Mock<IReleaseVersionService>(Strict);
            releaseVersionServiceMock
                .Setup(rvs => rvs.GetRelease(It.IsAny<Guid>()))
                .ReturnsAsync(releaseVersionViewModel)
                .Callback((Guid releaseVersionId) => newReleaseVersionId = releaseVersionId);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Organisations.AttachRange(organisations);

                var releaseService = BuildService(
                    contentDbContext: context,
                    releaseVersionService: releaseVersionServiceMock.Object
                );

                var result = await releaseService.CreateRelease(
                    new ReleaseCreateRequest
                    {
                        PublicationId = publication.Id,
                        Type = ReleaseType.OfficialStatistics,
                        Year = 2020,
                        TimePeriodCoverage = TimeIdentifier.AcademicYear,
                        PublishingOrganisations = organisationIds,
                    }
                );

                _organisationsValidator.Assert.ValidateOrganisationsWasCalled(
                    expectedOrganisationIds: organisationIds,
                    expectedPath: nameof(ReleaseVersionUpdateRequest.PublishingOrganisations).ToLowerFirst()
                );

                var viewModel = result.AssertRight();
                Assert.Equal(viewModel, releaseVersionViewModel);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var actualReleaseVersion = await context
                    .ReleaseVersions.Include(rv => rv.PublishingOrganisations)
                    .FirstAsync(rv => rv.Id == newReleaseVersionId);

                Assert.Equal(organisations.Length, actualReleaseVersion.PublishingOrganisations.Count);
                Assert.All(organisations, expectedOrganisation =>
                    Assert.Contains(actualReleaseVersion.PublishingOrganisations, o => expectedOrganisation.Id == o.Id)
                );
            }
        }
    }

    public class UpdateReleaseTests : ReleaseServiceTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task WhenSlugChanges_RaisesEvent(bool isPublicationArchived)
        {
            // Arrange
            Publication supersedingPublication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease(publishedVersions: 1)
                            .WithYear(2024)
                            .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                            .WithLabel("Final")
                            .WithSlug("2024-25-final"),
                    ]
                )
                .WithSupersededBy(isPublicationArchived ? supersedingPublication : null);
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var result = await sut.UpdateRelease(release.Id, new ReleaseUpdateRequest { Label = "Revised" });

                // Assert
                var viewModel = result.AssertRight();
                Assert.Equal("Revised", viewModel.Label);
                Assert.Equal("2024-25-revised", viewModel.Slug);

                _adminEventRaiser.Assert.OnReleaseSlugChangedWasRaised(
                    expectedReleaseId: release.Id,
                    expectedNewReleaseSlug: "2024-25-revised",
                    expectedPublicationId: publication.Id,
                    expectedPublicationSlug: publication.Slug,
                    expectedIsPublicationArchived: isPublicationArchived
                );
            }
        }

        [Theory]
        [InlineData("FINAL")]
        [InlineData("Final!")]
        public async Task WhenTitleChangesButSlugDoesNot_RaisesEvent(string newLabel)
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease(publishedVersions: 1)
                            .WithYear(2024)
                            .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                            .WithLabel("Final")
                            .WithSlug("2024-25-final"),
                    ]
                );
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var result = await sut.UpdateRelease(release.Id, new ReleaseUpdateRequest { Label = newLabel });

                // Assert
                var viewModel = result.AssertRight();
                Assert.Equal(newLabel, viewModel.Label);
                Assert.Equal("2024-25-final", viewModel.Slug);

                _adminEventRaiser.Assert.OnReleaseSlugChangedWasRaised(
                    expectedReleaseId: release.Id,
                    expectedNewReleaseSlug: "2024-25-final",
                    expectedPublicationId: publication.Id,
                    expectedPublicationSlug: publication.Slug,
                    expectedIsPublicationArchived: false
                );
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                Assert.Empty(context.ReleaseRedirects);
            }
        }

        [Fact]
        public async Task WhenLabelIsUnchanged_DoesNotRaiseEvent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease(publishedVersions: 1)
                            .WithYear(2024)
                            .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                            .WithLabel("Final")
                            .WithSlug("2024-25-final"),
                    ]
                );
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var result = await sut.UpdateRelease(release.Id, new ReleaseUpdateRequest { Label = "Final" });

                // Assert
                var viewModel = result.AssertRight();
                Assert.Equal("Final", viewModel.Label);
                Assert.Equal("2024-25-final", viewModel.Slug);

                _adminEventRaiser.Assert.OnReleaseSlugChangedWasNotRaised();
            }
        }

        [Theory]
        [InlineData("Revised", "2024-25-revised")]
        [InlineData("FINAL", "2024-25-final")]
        public async Task WhenReleaseIsNotPublished_DoesNotRaiseEvent(string newLabel, string expectedSlug)
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease(publishedVersions: 0, draftVersion: true)
                            .WithYear(2024)
                            .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                            .WithLabel("Final")
                            .WithSlug("2024-25-final"),
                    ]
                );
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var result = await sut.UpdateRelease(release.Id, new ReleaseUpdateRequest { Label = newLabel });

                // Assert
                var viewModel = result.AssertRight();
                Assert.Equal(newLabel, viewModel.Label);
                Assert.Equal(expectedSlug, viewModel.Slug);

                _adminEventRaiser.Assert.OnReleaseSlugChangedWasNotRaised();
            }
        }

        [Fact]
        public async Task WhenReleaseExists_ValidatesNewSlug()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithReleases(_ =>
                    [
                        _dataFixture
                            .DefaultRelease(publishedVersions: 1)
                            .WithYear(2024)
                            .WithTimePeriodCoverage(TimeIdentifier.AcademicYear)
                            .WithLabel("Final")
                            .WithSlug("2024-25-final"),
                    ]
                );
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var result = await sut.UpdateRelease(release.Id, new ReleaseUpdateRequest { Label = "Revised" });

                // Assert
                result.AssertRight();

                _releaseSlugValidator.Assert.ValidateNewSlugWasCalled(
                    expectedNewReleaseSlug: "2024-25-revised",
                    expectedPublicationId: publication.Id,
                    expectedReleaseId: release.Id
                );
            }
        }
    }

    private ReleaseService BuildService(
        ContentDbContext contentDbContext,
        IReleaseVersionService? releaseVersionService = null
    )
    {
        var userService = AlwaysTrueUserService();

        userService.Setup(s => s.GetUserId()).Returns(UserId);

        return new ReleaseService(
            context: contentDbContext,
            userService: userService.Object,
            releaseVersionService: releaseVersionService ?? Mock.Of<IReleaseVersionService>(Strict),
            releaseCacheService: new ReleaseCacheServiceMockBuilder().Build(),
            releasePublishingStatusRepository: new ReleasePublishingStatusRepositoryMockBuilder().Build(),
            redirectsCacheService: new RedirectsCacheServiceMockBuilder().Build(),
            adminEventRaiser: _adminEventRaiser.Build(),
            guidGenerator: new SequentialGuidGenerator(),
            organisationsValidator: _organisationsValidator.Build(),
            releaseSlugValidator: _releaseSlugValidator.Build()
        );
    }
}
