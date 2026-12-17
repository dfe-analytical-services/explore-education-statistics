#nullable enable
using AutoMapper;
using GovUk.Education.ExploreEducationStatistics.Admin.Options;
using GovUk.Education.ExploreEducationStatistics.Admin.Repositories;
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Security;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Enums;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Cache;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces.Methodologies;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.MockBuilders;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.Extensions;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces.Cache;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Public.Data.Model.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.MapperUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static Moq.MockBehavior;
using Release = GovUk.Education.ExploreEducationStatistics.Content.Model.Release;
using Theme = GovUk.Education.ExploreEducationStatistics.Content.Model.Theme;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class ThemeServiceTests
{
    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task CreateTheme()
    {
        await using var context = InMemoryApplicationDbContext();

        var publishingService = new Mock<IPublishingService>(Strict);

        publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

        var service = SetupThemeService(
            contentDbContext: context,
            publishingService: publishingService.Object,
            tenantKey: "egs"
        );

        var result = await service.CreateTheme(
            new ThemeSaveViewModel { Title = "Test theme", Summary = "Test summary" }
        );

        VerifyAllMocks(publishingService);

        result.AssertRight();

        Assert.Equal("Test theme", result.Right.Title);
        Assert.Equal("test-theme", result.Right.Slug);
        Assert.Equal("Test summary", result.Right.Summary);

        var savedTheme = await context.Themes.FindAsync(result.Right.Id);

        Assert.NotNull(savedTheme);
        Assert.Equal("Test theme", savedTheme.Title);
        Assert.Equal("test-theme", savedTheme.Slug);
        Assert.Equal("Test summary", savedTheme.Summary);
        Assert.Equal("egs", savedTheme.Tenant);
    }

    [Fact]
    public async Task CreateTheme_FailsNonUniqueSlug()
    {
        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(
                new Theme
                {
                    Title = "Test theme",
                    Slug = "test-theme",
                    Summary = "Test summary",
                }
            );

            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context);
            var result = await service.CreateTheme(
                new ThemeSaveViewModel { Title = "Test theme", Summary = "Test summary" }
            );

            result.AssertBadRequest(SlugNotUnique);
        }
    }

    [Fact]
    public async Task UpdateTheme()
    {
        string[] expectedPublicationSlugs = ["publication-slug-1", "publication-slug-2"];
        var theme = new Theme
        {
            Title = "Test theme",
            Slug = "test-theme",
            Summary = "Test summary",
            Publications =
            [
                .. expectedPublicationSlugs.Select(publicationSlug => new Publication { Slug = publicationSlug }),
            ],
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            // Arrange
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(It.IsAny<CancellationToken>())).ReturnsAsync(Unit.Instance);

            var adminEventRaiser = new AdminEventRaiserMockBuilder();

            var service = SetupThemeService(
                contentDbContext: context,
                publishingService: publishingService.Object,
                adminEventRaiser: adminEventRaiser.Build()
            );

            // Act
            var result = await service.UpdateTheme(
                theme.Id,
                new ThemeSaveViewModel { Title = "Updated theme", Summary = "Updated summary" }
            );

            // Assert
            VerifyAllMocks(publishingService);

            result.AssertRight();

            Assert.Equal("Updated theme", result.Right.Title);
            Assert.Equal("updated-theme", result.Right.Slug);
            Assert.Equal("Updated summary", result.Right.Summary);

            var savedTheme = await context.Themes.FindAsync(result.Right.Id);

            Assert.NotNull(savedTheme);
            Assert.Equal("Updated theme", savedTheme.Title);
            Assert.Equal("updated-theme", savedTheme.Slug);
            Assert.Equal("Updated summary", savedTheme.Summary);

            adminEventRaiser.Assert.OnThemeUpdatedWasRaised(actual => actual == savedTheme);
        }
    }

    [Fact]
    public async Task UpdateTheme_OtherTenant_ReturnsNotFound()
    {
        var theme = new Theme { Title = "Test theme", Tenant = "ees" };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, tenantKey: "egs");

            var result = await service.UpdateTheme(
                theme.Id,
                new ThemeSaveViewModel { Title = "Updated theme", Summary = "Updated summary" }
            );

            result.AssertNotFound();

            var savedTheme = await context.Themes.SingleAsync(t => t.Id == theme.Id);
            Assert.Equal("Test theme", savedTheme.Title);
        }
    }

    [Fact]
    public async Task UpdateTheme_FailsNonUniqueSlug()
    {
        var theme = new Theme
        {
            Title = "Test theme",
            Slug = "test-theme",
            Summary = "Test summary",
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            context.Add(
                new Theme
                {
                    Title = "Other theme",
                    Slug = "other-theme",
                    Summary = "Other summary",
                }
            );

            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context);
            var result = await service.UpdateTheme(
                theme.Id,
                new ThemeSaveViewModel { Title = "Other theme", Summary = "Updated summary" }
            );

            result.AssertBadRequest(SlugNotUnique);
        }
    }

    [Fact]
    public async Task GetTheme()
    {
        var theme = new Theme
        {
            Title = "Test theme",
            Slug = "test-theme",
            Summary = "Test summary",
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context);
            var result = await service.GetTheme(theme.Id);

            var viewModel = result.AssertRight();
            Assert.Equal(theme.Id, viewModel.Id);
            Assert.Equal("Test theme", viewModel.Title);
            Assert.Equal("test-theme", viewModel.Slug);
            Assert.Equal("Test summary", viewModel.Summary);
        }
    }

    [Fact]
    public async Task GetTheme_OtherTenant_ReturnsNotFound()
    {
        var theme = new Theme { Title = "Test theme", Tenant = "ees" };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, tenantKey: "egs");

            var result = await service.GetTheme(theme.Id);

            result.AssertNotFound();
        }
    }

    [Fact]
    public async Task GetThemes_CanManageAllTaxonomy_OnlyReturnsTenantThemes()
    {
        var contextId = Guid.NewGuid().ToString();

        var eesTheme = new Theme { Title = "EES theme", Tenant = "ees" };
        var egsTheme = new Theme { Title = "EGS theme", Tenant = "egs" };

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.AddRange(eesTheme, egsTheme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, tenantKey: "egs");

            var themes = (await service.GetThemes()).AssertRight();

            var themeViewModel = Assert.Single(themes);
            Assert.Equal(egsTheme.Id, themeViewModel.Id);
        }
    }

    [Fact]
    public async Task GetThemes_CanManageAllTaxonomy()
    {
        var contextId = Guid.NewGuid().ToString();

        var theme = new Theme { Title = "Theme A", Summary = "Test summary" };

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context);

            var themes = await service.GetThemes();

            Assert.Single(themes.Right);

            var themeViewModel = themes.Right[0];

            Assert.Equal(theme.Id, themeViewModel.Id);
            Assert.Equal("Theme A", themeViewModel.Title);
            Assert.Equal("Test summary", themeViewModel.Summary);
        }
    }

    [Fact]
    public async Task GetThemes_CannotManageAllTaxonomy()
    {
        User user = _fixture.DefaultUser();

        var (publication1, publication2, publication3) = _fixture
            .DefaultPublication()
            .ForIndex(0, s => s.SetTheme(_fixture.DefaultTheme()))
            .ForIndex(1, s => s.SetTheme(_fixture.DefaultTheme()))
            .ForIndex(2, s => s.SetTheme(_fixture.DefaultTheme()))
            .GenerateTuple3();

        var userPublicationRoles = _fixture
            .DefaultUserPublicationRole()
            // These roles should result in the theme being included.
            .ForIndex(0, s => s.SetUser(user).SetPublication(publication1).SetRole(PublicationRole.Approver))
            .ForIndex(1, s => s.SetUser(user).SetPublication(publication2).SetRole(PublicationRole.Drafter))
            // This one should not result in a duplicate as the role above already exists for the same publication with the same theme
            // (although, in theory, you should only have 1 publication role at a time per publication, we included it here for completeness to ensure
            // that duplicates aren't returned).
            .ForIndex(2, s => s.SetUser(user).SetPublication(publication1).SetRole(PublicationRole.Drafter))
            // This role should not result in the theme being included.
            // This role is for a different user
            .ForIndex(3, s =>
                s.SetUser(_fixture.DefaultUser()).SetPublication(publication3).SetRole(PublicationRole.Drafter)
            )
            .GenerateList(4);

        var userService = new Mock<IUserService>(Strict);
        userService.Setup(s => s.MatchesPolicy(SecurityPolicies.RegisteredUser)).ReturnsAsync(true);
        userService.Setup(s => s.MatchesPolicy(SecurityPolicies.CanManageAllTaxonomy)).ReturnsAsync(false);
        userService.Setup(s => s.GetUserId()).Returns(user.Id);

        var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(Strict);
        userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.ActiveOnly, [.. userPublicationRoles]);

        var service = SetupThemeService(
            userService: userService.Object,
            userPublicationRoleRepository: userPublicationRoleRepository.Object
        );

        var result = await service.GetThemes();

        var themes = result.AssertRight();

        Assert.Equal(2, themes.Count);

        Assert.Equal(publication1.ThemeId, themes[0].Id);
        Assert.Equal(publication1.Theme.Title, themes[0].Title);
        Assert.Equal(publication1.Theme.Summary, themes[0].Summary);

        Assert.Equal(publication2.ThemeId, themes[1].Id);
        Assert.Equal(publication2.Theme.Title, themes[1].Title);
        Assert.Equal(publication2.Theme.Summary, themes[1].Summary);

        VerifyAllMocks(userService, userPublicationRoleRepository);
    }

    [Fact]
    public async Task GetThemes_CannotManageAllTaxonomy_OnlyReturnsTenantThemes()
    {
        User user = _fixture.DefaultUser();

        var (eesPublication, egsPublication) = _fixture
            .DefaultPublication()
            .ForIndex(0, s => s.SetTheme(_fixture.DefaultTheme().WithTenant("ees")))
            .ForIndex(1, s => s.SetTheme(_fixture.DefaultTheme().WithTenant("egs")))
            .GenerateTuple2();

        var userPublicationRoles = _fixture
            .DefaultUserPublicationRole()
            .ForIndex(0, s => s.SetUser(user).SetPublication(eesPublication).SetRole(PublicationRole.Approver))
            .ForIndex(1, s => s.SetUser(user).SetPublication(egsPublication).SetRole(PublicationRole.Approver))
            .GenerateList(2);

        var userService = new Mock<IUserService>(Strict);
        userService.Setup(s => s.MatchesPolicy(SecurityPolicies.RegisteredUser)).ReturnsAsync(true);
        userService.Setup(s => s.MatchesPolicy(SecurityPolicies.CanManageAllTaxonomy)).ReturnsAsync(false);
        userService.Setup(s => s.GetUserId()).Returns(user.Id);

        var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(Strict);
        userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.ActiveOnly, [.. userPublicationRoles]);

        var service = SetupThemeService(
            userService: userService.Object,
            userPublicationRoleRepository: userPublicationRoleRepository.Object,
            tenantKey: "egs"
        );

        var themes = (await service.GetThemes()).AssertRight();

        var theme = Assert.Single(themes);
        Assert.Equal(egsPublication.ThemeId, theme.Id);

        VerifyAllMocks(userService, userPublicationRoleRepository);
    }

    [Fact]
    public async Task DeleteTheme()
    {
        Theme theme = _fixture.DefaultTheme().WithTitle("UI test theme to delete");

        Publication publication1 = _fixture
            .DefaultPublication()
            .WithReleases([
                _fixture.DefaultRelease(publishedVersions: 1),
                _fixture.DefaultRelease(publishedVersions: 1),
            ])
            .WithTheme(theme);

        Publication publication2 = _fixture
            .DefaultPublication()
            .WithReleases([_fixture.DefaultRelease(publishedVersions: 0, draftVersion: true)])
            .WithTheme(theme);

        Publication publication3 = _fixture.DefaultPublication().WithTheme(theme);

        Publication[] publications = [publication1, publication2, publication3];

        Methodology methodology = _fixture.DefaultMethodology().WithOwningPublication(publication1);

        // Publication.LatestPublishedReleaseVersionId and ReleaseVersion.PublicationId reference each other,
        // which a relational provider rejects as a circular dependency if both are inserted at once. Seed the
        // Publication without its latest published version, then point at it once the rows exist.
        var latestPublishedReleaseVersion = publication1.LatestPublishedReleaseVersion!;
        publication1.LatestPublishedReleaseVersion = null;
        publication1.LatestPublishedReleaseVersionId = null;

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var contentContext = fixture.CreateContext())
        {
            contentContext.Publications.AddRange(publications);
            contentContext.Methodologies.Add(methodology);
            await contentContext.SaveChangesAsync();
        }

        await using (var contentContext = fixture.CreateContext())
        {
            var publication = await contentContext.Publications.SingleAsync(p => p.Id == publication1.Id);
            publication.LatestPublishedReleaseVersionId = latestPublishedReleaseVersion.Id;
            await contentContext.SaveChangesAsync();
        }

        await using (var contentContext = fixture.CreateContext())
        {
            Assert.Equal(1, contentContext.Themes.Count());
            Assert.Equal(3, contentContext.Publications.Count());
            Assert.Equal(3, contentContext.Contacts.Count());
            Assert.Equal(1, contentContext.PublicationMethodologies.Count());
            Assert.Equal(1, contentContext.Methodologies.Count());
            Assert.Equal(3, contentContext.Releases.Count());
            Assert.Equal(3, contentContext.ReleaseVersions.Count());
        }

        var adminEventRaiser = new AdminEventRaiserMockBuilder();
        var methodologyService = new Mock<IMethodologyService>(Strict);
        var publishingService = new Mock<IPublishingService>(Strict);
        var publicationCacheService = new Mock<IPublicationCacheService>(Strict);

        await using (var contentContext = fixture.CreateContext())
        {
            var service = SetupThemeService(
                contentContext,
                adminEventRaiser: adminEventRaiser.Build(),
                methodologyService: methodologyService.Object,
                publishingService: publishingService.Object,
                releaseVersionService: new TestReleaseVersionService(contentContext),
                publicationCacheService: publicationCacheService.Object
            );

            methodologyService.Setup(s => s.DeleteMethodology(methodology.Id, true)).ReturnsAsync(Unit.Instance);

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            foreach (var publicationToDelete in publications)
            {
                publicationCacheService
                    .Setup(s => s.RemovePublication(publicationToDelete.Slug))
                    .Returns(Task.CompletedTask);
            }

            var result = await service.DeleteThemes([theme.Id]);

            VerifyAllMocks(methodologyService, publishingService, publicationCacheService);

            result.AssertRight();

            foreach (var publication in publications)
            {
                adminEventRaiser.Assert.OnPublicationDeletedWasRaised(
                    publication.Id,
                    publication.Slug,
                    [.. publication.Releases.Select(release => release.Id)]
                );
            }
        }

        await using (var contentContext = fixture.CreateContext())
        {
            Assert.Empty(contentContext.Themes);
            Assert.Empty(contentContext.Publications);
            Assert.Empty(contentContext.ReleaseVersions);
            Assert.Empty(contentContext.Contacts);
        }
    }

    [Fact]
    public async Task DeleteTheme_ReleaseVersionsDeletedByDataSetVersionOrder()
    {
        var theme = new Theme { Id = Guid.NewGuid(), Title = "UI test theme to delete" };

        Publication publication = _fixture.DefaultPublication().WithTheme(theme);

        ReleaseVersion releaseVersion1 = _fixture
            .DefaultReleaseVersion()
            .WithRelease(_fixture.DefaultRelease().WithPublication(publication));

        ReleaseFile releaseVersion1ReleaseFile = _fixture.DefaultReleaseFile().WithReleaseVersion(releaseVersion1);

        ReleaseVersion releaseVersion2 = _fixture
            .DefaultReleaseVersion()
            .WithRelease(_fixture.DefaultRelease().WithPublication(publication));

        ReleaseFile releaseVersion2ReleaseFile = _fixture.DefaultReleaseFile().WithReleaseVersion(releaseVersion2);

        ReleaseVersion releaseVersion3 = _fixture
            .DefaultReleaseVersion()
            .WithRelease(_fixture.DefaultRelease().WithPublication(publication));

        ReleaseFile releaseVersion3ReleaseFile = _fixture.DefaultReleaseFile().WithReleaseVersion(releaseVersion3);

        DataSet dataSet = _fixture.DefaultDataSet();

        var dataSetVersions = _fixture
            .DefaultDataSetVersion()
            .WithDataSet(dataSet)
            .ForIndex(0, s =>
                s.SetRelease(_fixture.DefaultDataSetVersionRelease().WithReleaseFileId(releaseVersion1ReleaseFile.Id))
            )
            .ForIndex(1, s =>
                s.SetRelease(_fixture.DefaultDataSetVersionRelease().WithReleaseFileId(releaseVersion3ReleaseFile.Id))
            )
            .ForIndex(2, s =>
                s.SetRelease(_fixture.DefaultDataSetVersionRelease().WithReleaseFileId(releaseVersion2ReleaseFile.Id))
            )
            .GenerateList();

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var contentContext = fixture.CreateContext())
        {
            contentContext.ReleaseVersions.AddRange(releaseVersion1, releaseVersion2, releaseVersion3);
            contentContext.ReleaseFiles.AddRange(
                releaseVersion1ReleaseFile,
                releaseVersion2ReleaseFile,
                releaseVersion3ReleaseFile
            );
            await contentContext.SaveChangesAsync();
        }

        var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
        var publishingService = new Mock<IPublishingService>(Strict);
        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);

        var publicDataDbContext = new Mock<PublicDataDbContext>();
        publicDataDbContext.SetupGet(c => c.DataSetVersions).ReturnsDbSet(dataSetVersions);

        await using (var contentContext = fixture.CreateContext())
        {
            var service = SetupThemeService(
                contentDbContext: contentContext,
                publicDataDbContext: publicDataDbContext.Object,
                publishingService: publishingService.Object,
                releaseVersionService: releaseVersionService.Object
            );

            var releaseVersionDeleteSequence = new MockSequence();

            var releaseVersionIdsInExpectedDeleteOrder = new List<Guid>
            {
                releaseVersion2.Id,
                releaseVersion3.Id,
                releaseVersion1.Id,
            };

            releaseVersionIdsInExpectedDeleteOrder.ForEach(releaseVersionId =>
                releaseVersionService
                    .InSequence(releaseVersionDeleteSequence)
                    .Setup(s => s.DeleteTestReleaseVersion(releaseVersionId, CancellationToken.None))
                    .ReturnsAsync(Unit.Instance)
            );

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var result = await service.DeleteThemes([theme.Id]);

            VerifyAllMocks(releaseDataFileService, publishingService, releaseVersionService);

            result.AssertRight();
        }
    }

    [Fact]
    public async Task DeleteTheme_ReleaseVersionsDeletedByVersionOrder()
    {
        var theme = new Theme { Id = Guid.NewGuid(), Title = "UI test theme to delete" };

        Publication publication = _fixture.DefaultPublication().WithTheme(theme);

        Release release1 = _fixture
            .DefaultRelease()
            .WithPublication(publication)
            .WithCreated(DateTime.UtcNow.AddDays(-1));

        Release release2 = _fixture
            .DefaultRelease()
            .WithPublication(publication)
            .WithCreated(DateTime.UtcNow.AddDays(-2));

        ReleaseVersion release1Version1 = _fixture.DefaultReleaseVersion().WithVersion(0).WithRelease(release1);

        ReleaseVersion release1Version2 = _fixture.DefaultReleaseVersion().WithVersion(1).WithRelease(release1);

        ReleaseVersion release1Version2Cancelled = _fixture
            .DefaultReleaseVersion()
            .WithVersion(1)
            .WithSoftDeleted()
            .WithRelease(release1);

        ReleaseVersion release1Version3 = _fixture.DefaultReleaseVersion().WithVersion(2).WithRelease(release1);

        ReleaseVersion release2Version1 = _fixture.DefaultReleaseVersion().WithVersion(0).WithRelease(release2);

        ReleaseVersion release2Version2 = _fixture.DefaultReleaseVersion().WithVersion(1).WithRelease(release2);

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var contentContext = fixture.CreateContext())
        {
            contentContext.ReleaseVersions.AddRange(
                release1Version1,
                release1Version3,
                release1Version2Cancelled,
                release1Version2,
                release2Version1,
                release2Version2
            );

            await contentContext.SaveChangesAsync();
        }

        var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
        var publishingService = new Mock<IPublishingService>(Strict);
        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);

        await using (var contentContext = fixture.CreateContext())
        {
            var service = SetupThemeService(
                contentDbContext: contentContext,
                publishingService: publishingService.Object,
                releaseVersionService: releaseVersionService.Object
            );

            var releaseVersionDeleteSequence = new MockSequence();

            var releaseVersionIdsInExpectedDeleteOrder = new List<Guid>
            {
                // Expect the ReleaseVersions from the more recent Release to be deleted first.
                release1Version3.Id,
                release1Version2.Id,
                release1Version2Cancelled.Id,
                release1Version1.Id,
                release2Version2.Id,
                release2Version1.Id,
            };

            releaseVersionIdsInExpectedDeleteOrder.ForEach(releaseVersionId =>
                releaseVersionService
                    .InSequence(releaseVersionDeleteSequence)
                    .Setup(s => s.DeleteTestReleaseVersion(releaseVersionId, CancellationToken.None))
                    .ReturnsAsync(Unit.Instance)
            );

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var result = await service.DeleteThemes([theme.Id]);

            VerifyAllMocks(releaseDataFileService, publishingService, releaseVersionService);

            result.AssertRight();
        }
    }

    [Fact]
    public async Task DeleteTheme_ReleaseVersionsDeletedInCorrectOrder()
    {
        var themeId = Guid.NewGuid();
        var publicationId = Guid.NewGuid();

        var releaseVersion1Id = Guid.NewGuid();
        var releaseVersion2Id = Guid.NewGuid();
        var releaseVersion3Id = Guid.NewGuid();
        var releaseVersion4Id = Guid.NewGuid();

        var releaseVersionIdsInExpectedDeleteOrder = AsList(
            releaseVersion4Id,
            releaseVersion3Id,
            releaseVersion2Id,
            releaseVersion1Id
        );

        var theme = new Theme { Id = themeId, Title = "UI test theme" };

        var publication = new Publication
        {
            Id = publicationId,
            Theme = theme,
            ReleaseVersions =
            [
                new ReleaseVersion { Id = releaseVersion2Id, PreviousVersionId = releaseVersion1Id },
                new ReleaseVersion { Id = releaseVersion1Id },
                new ReleaseVersion { Id = releaseVersion4Id, PreviousVersionId = releaseVersion3Id },
                new ReleaseVersion { Id = releaseVersion3Id, PreviousVersionId = releaseVersion2Id },
            ],
            Contact = NewContact(),
        };

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var contentContext = fixture.CreateContext())
        {
            contentContext.Publications.Add(publication);
            contentContext.Themes.Add(theme);
            await contentContext.SaveChangesAsync();

            Assert.Equal(1, contentContext.Publications.Count());
            Assert.Equal(1, contentContext.Themes.Count());
            Assert.Equal(4, contentContext.ReleaseVersions.Count());
        }

        var publishingService = new Mock<IPublishingService>(Strict);
        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);

        await using (var contentContext = fixture.CreateContext())
        {
            var service = SetupThemeService(
                contentContext,
                publishingService: publishingService.Object,
                releaseVersionService: releaseVersionService.Object
            );

            var releaseVersionDeleteSequence = new MockSequence();

            releaseVersionIdsInExpectedDeleteOrder.ForEach(releaseVersionId =>
                releaseVersionService
                    .InSequence(releaseVersionDeleteSequence)
                    .Setup(s => s.DeleteTestReleaseVersion(releaseVersionId, CancellationToken.None))
                    .ReturnsAsync(Unit.Instance)
            );

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var result = await service.DeleteThemes([themeId]);

            VerifyAllMocks(publishingService, releaseVersionService);

            result.AssertRight();
        }

        await using (var context = fixture.CreateContext())
        {
            Assert.Equal(0, context.Publications.Count());
            Assert.Equal(0, context.Themes.Count());
        }
    }

    [Fact]
    public async Task DeleteTheme_DisallowedByConfiguration()
    {
        var theme = new Theme
        {
            Title = "UI test theme",
            Publications = [new() { Title = "UI test publication 1" }, new() { Title = "UI test publication 2" }],
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, enableThemeDeletion: false);

            var result = await service.DeleteThemes([theme.Id]);
            result.AssertForbidden();

            Assert.Equal(1, await context.Themes.CountAsync());
        }
    }

    [Fact]
    public async Task DeleteTheme_OtherThemesUnaffected()
    {
        var releaseVersionId = Guid.NewGuid();

        var theme = new Theme { Id = Guid.NewGuid(), Title = "UI test theme to delete" };

        ReleaseVersion releaseVersion = _fixture
            .DefaultReleaseVersion()
            .WithId(releaseVersionId)
            .WithRelease(_fixture.DefaultRelease().WithPublication(_fixture.DefaultPublication().WithTheme(theme)));

        Methodology methodology = _fixture
            .DefaultMethodology()
            .WithOwningPublication(releaseVersion.Release.Publication);

        var otherReleaseVersionId = Guid.NewGuid();

        var otherTheme = new Theme { Id = Guid.NewGuid(), Title = "UI test theme to retain" };

        ReleaseVersion otherReleaseVersion = _fixture
            .DefaultReleaseVersion()
            .WithId(otherReleaseVersionId)
            .WithRelease(
                _fixture.DefaultRelease().WithPublication(_fixture.DefaultPublication().WithTheme(otherTheme))
            );

        Methodology otherMethodology = _fixture
            .DefaultMethodology()
            .WithOwningPublication(otherReleaseVersion.Release.Publication);

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var contentContext = fixture.CreateContext())
        {
            contentContext.Methodologies.AddRange(methodology, otherMethodology);
            contentContext.ReleaseVersions.AddRange(releaseVersion, otherReleaseVersion);
            contentContext.Themes.AddRange(theme, otherTheme);

            await contentContext.SaveChangesAsync();

            Assert.Equal(2, contentContext.Publications.Count());
            Assert.Equal(2, contentContext.Themes.Count());
            Assert.Equal(2, contentContext.Methodologies.Count());
            Assert.Equal(2, contentContext.PublicationMethodologies.Count());
        }

        var releaseDataFileService = new Mock<IReleaseDataFileService>(Strict);
        var methodologyService = new Mock<IMethodologyService>(Strict);
        var publishingService = new Mock<IPublishingService>(Strict);
        var releaseVersionService = new Mock<IReleaseVersionService>(Strict);

        await using (var contentContext = fixture.CreateContext())
        {
            var service = SetupThemeService(
                contentContext,
                methodologyService: methodologyService.Object,
                publishingService: publishingService.Object,
                releaseVersionService: releaseVersionService.Object
            );

            methodologyService.Setup(s => s.DeleteMethodology(methodology.Id, true)).ReturnsAsync(Unit.Instance);

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            releaseVersionService
                .Setup(s => s.DeleteTestReleaseVersion(releaseVersionId, CancellationToken.None))
                .ReturnsAsync(Unit.Instance);

            var result = await service.DeleteThemes([theme.Id]);

            VerifyAllMocks(releaseDataFileService, methodologyService, publishingService, releaseVersionService);

            result.AssertRight();
        }

        await using (var context = fixture.CreateContext())
        {
            Assert.Equal(otherReleaseVersion.Publication.Id, context.Publications.Single().Id);
            Assert.Equal(otherTheme.Id, context.Themes.Single().Id);
        }
    }

    [Fact]
    public async Task DeleteUITestThemes()
    {
        // Arrange
        var uiTestTheme1Id = Guid.NewGuid();
        var standardTitleThemeId = Guid.NewGuid();

        var uiTestThemePublication = new Publication
        {
            ThemeId = uiTestTheme1Id,
            Title = "UI test theme",
            Contact = NewContact(),
        };

        var standardTitleThemePublication = new Publication
        {
            ThemeId = standardTitleThemeId,
            Title = "Standard title theme",
            Contact = NewContact(),
        };

        var uiTestTheme = new Theme
        {
            Id = uiTestTheme1Id,
            Title = "UI test theme",
            Publications = [uiTestThemePublication],
        };

        var standardTitleTheme = new Theme
        {
            Id = standardTitleThemeId,
            Title = "Standard title",
            Publications = [standardTitleThemePublication],
        };

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var context = fixture.CreateContext())
        {
            await context.AddRangeAsync(
                uiTestTheme,
                uiTestThemePublication,
                standardTitleTheme,
                standardTitleThemePublication
            );
            await context.SaveChangesAsync();
        }

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);

            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            // Arrange
            var service = SetupThemeService(contentDbContext: context, publishingService: publishingService.Object);

            // Act
            await service.DeleteUITestThemes();

            // Assert
            VerifyAllMocks(publishingService);
        }

        await using (var context = fixture.CreateContext())
        {
            var themesResult = await context.Themes.ToListAsync();
            var publicationsResult = await context.Publications.ToListAsync();

            Assert.Single(themesResult);
            Assert.Single(publicationsResult);
            Assert.DoesNotContain(themesResult, theme => theme.Title is "UI test theme");
        }
    }

    [Fact]
    public async Task DeleteUITestThemes_DisallowedByConfiguration()
    {
        var theme = new Theme
        {
            Title = "UI test theme",
            Publications = [new() { Title = "UI test publication 1" }, new() { Title = "UI test publication 2" }],
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, enableThemeDeletion: false);

            var result = await service.DeleteUITestThemes();
            result.AssertForbidden();

            Assert.Equal(1, await context.Themes.CountAsync());
        }
    }

    [Fact]
    public async Task DeleteThemes_Success_DeletesAllSpecifiedThemes()
    {
        var theme1 = new Theme { Id = Guid.NewGuid(), Title = "Theme 1 to delete" };
        var theme2 = new Theme { Id = Guid.NewGuid(), Title = "Theme 2 to delete" };
        var otherTheme = new Theme { Id = Guid.NewGuid(), Title = "Theme to retain" };

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var context = fixture.CreateContext())
        {
            context.Themes.AddRange(theme1, theme2, otherTheme);
            await context.SaveChangesAsync();
        }

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var redirectsCacheService = new RedirectsCacheServiceMockBuilder();

            var service = SetupThemeService(
                contentDbContext: context,
                publishingService: publishingService.Object,
                redirectsCacheService: redirectsCacheService.Build()
            );
            var result = await service.DeleteThemes([theme1.Id, theme2.Id]);

            VerifyAllMocks(publishingService);
            redirectsCacheService.Assert.UpdateRedirectsCalled();
            result.AssertRight();
        }

        await using (var context = fixture.CreateContext())
        {
            var remainingThemes = await context.Themes.ToListAsync();
            Assert.Single(remainingThemes);
            Assert.Equal(otherTheme.Id, remainingThemes[0].Id);
        }
    }

    [Fact]
    public async Task DeleteThemes_PublicationSupersededByDeletedPublication_SupersededByCleared()
    {
        Theme themeToDelete = _fixture.DefaultTheme();
        Theme themeToRetain = _fixture.DefaultTheme();

        Publication supersedingPublication = _fixture.DefaultPublication().WithTheme(themeToDelete);

        Publication supersededPublication = _fixture
            .DefaultPublication()
            .WithTheme(themeToRetain)
            .WithSupersededBy(supersedingPublication);

        using var fixture = new SqliteContentDbContextFixture();

        await using (var context = fixture.CreateContext())
        {
            context.Publications.AddRange(supersedingPublication, supersededPublication);
            await context.SaveChangesAsync();
        }

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var service = SetupThemeService(contentDbContext: context, publishingService: publishingService.Object);

            var result = await service.DeleteThemes([themeToDelete.Id]);

            VerifyAllMocks(publishingService);
            result.AssertRight();
        }

        await using (var context = fixture.CreateContext())
        {
            // The superseded Publication belongs to a Theme that was not deleted, so it must survive with its
            // reference to the deleted Publication cleared. SQL Server cannot do this for us, as it rejects
            // cascading actions on self-referencing foreign keys.
            var remainingPublication = Assert.Single(await context.Publications.ToListAsync());
            Assert.Equal(supersededPublication.Id, remainingPublication.Id);
            Assert.Null(remainingPublication.SupersededById);
        }
    }

    [Fact]
    public async Task DeleteThemes_ReleaseIsRolloverSourceForReleaseInRetainedTheme_RolloverSourceReleaseIdCleared()
    {
        Theme themeToDelete = _fixture.DefaultTheme();
        Theme themeToRetain = _fixture.DefaultTheme();

        Publication publicationToDelete = _fixture.DefaultPublication().WithTheme(themeToDelete);

        Release sourceRelease = _fixture.DefaultRelease().WithPublication(publicationToDelete).Generate();

        Publication publicationToRetain = _fixture.DefaultPublication().WithTheme(themeToRetain);

        Release rolloverRelease = _fixture
            .DefaultRelease()
            .WithPublication(publicationToRetain)
            .WithRolloverSourceRelease(sourceRelease)
            .Generate();

        using var fixture = new SqliteContentDbContextFixture();

        await using (var context = fixture.CreateContext())
        {
            context.Publications.AddRange(publicationToDelete, publicationToRetain);
            context.Releases.AddRange(sourceRelease, rolloverRelease);
            await context.SaveChangesAsync();
        }

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var service = SetupThemeService(contentDbContext: context, publishingService: publishingService.Object);

            var result = await service.DeleteThemes([themeToDelete.Id]);

            VerifyAllMocks(publishingService);
            result.AssertRight();
        }

        await using (var context = fixture.CreateContext())
        {
            // The rollover Release belongs to a Theme that was not deleted, so it must survive with its
            // reference to the deleted source Release cleared. SQL Server cannot do this for us, as it
            // rejects cascading actions on self-referencing foreign keys.
            var remainingRelease = Assert.Single(await context.Releases.ToListAsync());
            Assert.Equal(rolloverRelease.Id, remainingRelease.Id);
            Assert.Null(remainingRelease.RolloverSourceReleaseId);
        }
    }

    [Fact]
    public async Task DeleteThemes_ThemeNotFound_OthersDeleted_LogsWarningAndSucceeds()
    {
        var theme = new Theme { Id = Guid.NewGuid(), Title = "Theme to delete" };
        var missingThemeId = Guid.NewGuid();

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var context = fixture.CreateContext())
        {
            context.Themes.Add(theme);
            await context.SaveChangesAsync();
        }

        var logger = new Mock<ILogger<ThemeService>>();

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var service = SetupThemeService(
                contentDbContext: context,
                publishingService: publishingService.Object,
                logger: logger.Object
            );

            var result = await service.DeleteThemes([missingThemeId, theme.Id]);

            VerifyAllMocks(publishingService);

            // A 404 alongside a successful deletion would misleadingly suggest that nothing was deleted,
            // so the missing Theme is only logged
            result.AssertRight();

            VerifyLoggedWarningContaining(logger, missingThemeId.ToString());
        }

        await using (var context = fixture.CreateContext())
        {
            Assert.Empty(await context.Themes.ToListAsync());
        }
    }

    [Fact]
    public async Task DeleteThemes_NoThemesFound_ReturnsNotFound()
    {
        var missingThemeId = Guid.NewGuid();
        var otherTheme = new Theme { Id = Guid.NewGuid(), Title = "Theme to retain" };

        using var fixture = new SqliteContentDbContextFixture(enforceForeignKeys: false);

        await using (var context = fixture.CreateContext())
        {
            context.Themes.Add(otherTheme);
            await context.SaveChangesAsync();
        }

        var logger = new Mock<ILogger<ThemeService>>();

        await using (var context = fixture.CreateContext())
        {
            var publishingService = new Mock<IPublishingService>(Strict);
            publishingService.Setup(s => s.TaxonomyChanged(CancellationToken.None)).ReturnsAsync(Unit.Instance);

            var service = SetupThemeService(
                contentDbContext: context,
                publishingService: publishingService.Object,
                logger: logger.Object
            );

            var result = await service.DeleteThemes([missingThemeId]);

            VerifyAllMocks(publishingService);

            // Nothing was deleted, so the caller is told that the Theme they asked for doesn't exist
            result
                .AssertLeft()
                .AssertNotFoundWithValidationProblem<Theme, Guid>(expectedId: missingThemeId, expectedPath: "themeIds");

            VerifyLoggedWarningContaining(logger, missingThemeId.ToString());
        }

        await using (var context = fixture.CreateContext())
        {
            Assert.Single(await context.Themes.ToListAsync());
        }
    }

    [Fact]
    public async Task DeleteThemes_DisallowedByConfiguration_ThemeNotDeleted()
    {
        var theme = new Theme { Id = Guid.NewGuid(), Title = "Theme to delete" };

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            context.Themes.Add(theme);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupThemeService(context, enableThemeDeletion: false);

            var result = await service.DeleteThemes([theme.Id]);
            result.AssertForbidden();

            Assert.Equal(1, await context.Themes.CountAsync());
        }
    }

    [Fact]
    public async Task DeleteThemes_DisallowedInProduction_ThemeNotDeleted()
    {
        var service = SetupThemeService(enableThemeDeletion: false);

        var result = await service.DeleteThemes([Guid.NewGuid()]);
        result.AssertForbidden();
    }

    /// <summary>
    /// A <see cref="Contact"/> with all of its required fields set. Unlike the in-memory provider, a relational
    /// provider enforces the not-null constraints on these columns.
    /// </summary>
    private static Contact NewContact() =>
        new()
        {
            Id = Guid.NewGuid(),
            TeamName = "Team name",
            TeamEmail = "test@example.com",
            ContactName = "Contact name",
        };

    /// <summary>
    /// Asserts that a warning containing <paramref name="expectedText"/> was logged. The ILogger logging
    /// methods are extension methods, so the underlying <see cref="ILogger.Log{TState}"/> call is verified.
    /// </summary>
    private static void VerifyLoggedWarningContaining<T>(Mock<ILogger<T>> logger, string expectedText)
    {
        logger.Verify(
            l =>
                l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(expectedText)),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    private static ThemeService SetupThemeService(
        ContentDbContext? contentDbContext = null,
        PublicDataDbContext? publicDataDbContext = null,
        IMapper? mapper = null,
        IUserService? userService = null,
        IMethodologyService? methodologyService = null,
        IPublishingService? publishingService = null,
        IReleaseVersionService? releaseVersionService = null,
        IAdminEventRaiser? adminEventRaiser = null,
        IUserPublicationRoleRepository? userPublicationRoleRepository = null,
        IRedirectsCacheService? redirectsCacheService = null,
        IPublicationCacheService? publicationCacheService = null,
        ILogger<ThemeService>? logger = null,
        bool enableThemeDeletion = true,
        string tenantKey = TenantOptions.DefaultKey
    )
    {
        contentDbContext ??= new Mock<ContentDbContext>().Object;

        if (publicDataDbContext == null)
        {
            var publicDataDbContextMock = new Mock<PublicDataDbContext>();
            publicDataDbContextMock.SetupGet(dbContext => dbContext.DataSetVersions).ReturnsDbSet([]);
            publicDataDbContext = publicDataDbContextMock.Object;
        }

        return new ThemeService(
            appOptions: new AppOptions { EnableThemeDeletion = enableThemeDeletion }.ToOptionsWrapper(),
            tenantOptions: new TenantOptions { Key = tenantKey }.ToOptionsWrapper(),
            contentDbContext: contentDbContext,
            dataSetVersionRepository: new DataSetVersionRepository(
                contentDbContext: contentDbContext,
                publicDataDbContext: publicDataDbContext
            ),
            mapper ?? AdminMapper(),
            userService ?? AlwaysTrueUserService().Object,
            methodologyService ?? Mock.Of<IMethodologyService>(Strict),
            publishingService ?? Mock.Of<IPublishingService>(Strict),
            releaseVersionService ?? Mock.Of<IReleaseVersionService>(Strict),
            adminEventRaiser ?? new AdminEventRaiserMockBuilder().Build(),
            userPublicationRoleRepository ?? Mock.Of<IUserPublicationRoleRepository>(Strict),
            redirectsCacheService ?? new RedirectsCacheServiceMockBuilder().Build(),
            publicationCacheService ?? Mock.Of<IPublicationCacheService>(),
            logger ?? Mock.Of<ILogger<ThemeService>>()
        );
    }

    private class TestReleaseVersionService(ContentDbContext context) : IReleaseVersionService
    {
        public async Task<Either<ActionResult, Unit>> DeleteTestReleaseVersion(
            Guid releaseVersionId,
            CancellationToken cancellationToken
        )
        {
            var releaseVersion = await context.ReleaseVersions.FirstAsync(
                rv => rv.Id == releaseVersionId,
                cancellationToken
            );
            context.ReleaseVersions.Remove(releaseVersion);
            await context.SaveChangesAsync(cancellationToken);
            return Unit.Instance;
        }

        public Task<Either<ActionResult, DeleteReleasePlanViewModel>> GetDeleteReleaseVersionPlan(
            Guid releaseVersionId,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, Unit>> DeleteReleaseVersion(
            Guid releaseVersionId,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, ReleaseVersionViewModel>> GetRelease(Guid releaseVersionId) =>
            throw new NotImplementedException();

        public Task<Either<ActionResult, ReleasePublicationStatusViewModel>> GetReleasePublicationStatus(
            Guid releaseVersionId
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, ReleaseVersionViewModel>> UpdateReleaseVersion(
            Guid releaseVersionId,
            ReleaseVersionUpdateRequest request
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, Unit>> UpdatePreReleaseAccessList(
            Guid releaseVersionId,
            ReleaseVersionPreReleaseAccessListUpdateRequest request,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotImplementedException();
        }

        public Task<Either<ActionResult, Unit>> UpdatePublishedDisplayDate(
            Guid releaseVersionId,
            ReleaseVersionPublishedDisplayDateUpdateRequest request
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, IdTitleViewModel>> GetLatestPublishedRelease(Guid publicationId) =>
            throw new NotImplementedException();

        public Task<Either<ActionResult, List<ReleaseVersionSummaryViewModel>>> ListReleasesWithStatuses(
            params ReleaseApprovalStatus[] releaseApprovalStatues
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, List<ReleaseVersionSummaryViewModel>>> ListUsersReleasesForApproval() =>
            throw new NotImplementedException();

        public Task<Either<ActionResult, List<ReleaseVersionSummaryViewModel>>> ListScheduledReleases() =>
            throw new NotImplementedException();

        public Task<Either<ActionResult, DeleteDataFilePlanViewModel>> GetDeleteDataFilePlan(
            Guid releaseVersionId,
            Guid fileId,
            CancellationToken cancellationToken = default
        ) => throw new NotImplementedException();

        public Task<Either<ActionResult, Unit>> RemoveDataFiles(Guid releaseVersionId, Guid fileId) =>
            throw new NotImplementedException();

        public Task<Either<ActionResult, DataImportStatusViewModel>> GetDataFileImportStatus(
            Guid releaseVersionId,
            Guid fileId
        ) => throw new NotImplementedException();
    }
}
