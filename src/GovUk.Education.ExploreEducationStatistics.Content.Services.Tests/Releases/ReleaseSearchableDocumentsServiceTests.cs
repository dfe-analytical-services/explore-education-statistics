using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Chart;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Tests.Releases;

public abstract class ReleaseSearchableDocumentsServiceTests
{
    private readonly DataFixture _dataFixture = new();

    public class GetLatestReleaseAsSearchableDocumentTests : ReleaseSearchableDocumentsServiceTests
    {
        [Fact]
        public async Task WhenPublicationAndReleaseExist_ReturnsExpectedSearchableDocument()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];
            releaseVersion.PublishingOrganisations = _dataFixture.DefaultOrganisation().GenerateList(2);

            releaseVersion.HeadlinesSection = _dataFixture
                .DefaultContentSection(ContentSectionType.Headlines)
                .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Headlines content</p>")]);

            releaseVersion.SummarySection = _dataFixture
                .DefaultContentSection(ContentSectionType.ReleaseSummary)
                .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Summary content</p>")]);

            releaseVersion.GenericContent =
            [
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 1")
                    .WithContentBlocks([
                        _dataFixture.DefaultHtmlBlock().WithBody("<p>Section 1 block 1 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithBody("<p>Section 1 block 2 content</p>"),
                    ]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 2")
                    .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Section 2 block 1 content</p>")]),
            ];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Summary</h3>
                            <p>Summary content</p>
                            <h3>Headlines</h3>
                            <p>Headlines content</p>
                            <h3>Section 1</h3>
                            <p>Section 1 block 1 content</p>
                            <p>Section 1 block 2 content</p>
                            <h3>Section 2</h3>
                            <p>Section 2 block 1 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple([
                    () => Assert.Equal(release.Id, actual.ReleaseId),
                    () => Assert.Equal(release.Slug, actual.ReleaseSlug),
                    () => Assert.Equal(releaseVersion.Id, actual.ReleaseVersionId),
                    () => Assert.Equal(publication.Id, actual.PublicationId),
                    () => Assert.Equal(publication.Slug, actual.PublicationSlug),
                    () => Assert.Equal(publication.Summary, actual.Summary),
                    () => Assert.Equal(publication.Title, actual.PublicationTitle),
                    () => Assert.Equal(releaseVersion.PublishedDisplayDate!.Value, actual.Published),
                    () => Assert.Equal(publication.Theme.Id, actual.ThemeId),
                    () => Assert.Equal(publication.Theme.Title, actual.ThemeTitle),
                    () => Assert.Equal(releaseVersion.Type.ToString(), actual.Type),
                    () => Assert.Equal(releaseVersion.Type.ToSearchDocumentTypeBoost(), actual.TypeBoost),
                    () =>
                        Assert.Equal(
                            releaseVersion.PublishingOrganisations.Select(organisation => organisation.Id),
                            actual.PublishingOrganisations.Select(publishingOrganisation => publishingOrganisation.Id)
                        ),
                    () =>
                        Assert.Equal(
                            releaseVersion.PublishingOrganisations.Select(organisation => organisation.Title),
                            actual.PublishingOrganisations.Select(publishingOrganisation =>
                                publishingOrganisation.Title
                            )
                        ),
                    .. GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent),
                ]);
            }
        }

        [Fact]
        public async Task WhenPublishingOrganisationsExist_ReturnsPublishingOrganisationsOrderedByTitle()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var releaseVersion = publication.Releases[0].Versions[0];

            releaseVersion.PublishingOrganisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle("Organisation A"))
                .ForIndex(2, s => s.SetTitle("Organisation B"))
                .GenerateList(3);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var result = outcome.AssertRight();

                var expectedOrganisations = releaseVersion
                    .PublishingOrganisations.OrderBy(o => o.Title, StringComparer.InvariantCulture)
                    .ToArray();

                Assert.Equal(expectedOrganisations.Length, result.PublishingOrganisations.Length);
                Assert.All(
                    expectedOrganisations,
                    (expectedOrganisation, index) =>
                    {
                        var actualOrganisation = result.PublishingOrganisations[index];
                        Assert.Equal(expectedOrganisation.Id, actualOrganisation.Id);
                        Assert.Equal(expectedOrganisation.Title, actualOrganisation.Title);
                    }
                );
            }
        }

        [Fact]
        public async Task WhenDepartmentForEducationExists_ReturnsItFirstThenOthersOrderedByTitle()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var releaseVersion = publication.Releases[0].Versions[0];

            releaseVersion.PublishingOrganisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle(Organisation.DepartmentForEducationTitle))
                .ForIndex(2, s => s.SetTitle("Organisation A"))
                .ForIndex(3, s => s.SetTitle("Organisation B"))
                .GenerateList(4);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var result = outcome.AssertRight();

                string[] expectedTitles =
                [
                    Organisation.DepartmentForEducationTitle,
                    "Organisation A",
                    "Organisation B",
                    "Organisation C",
                ];

                Assert.Equal(expectedTitles, result.PublishingOrganisations.Select(o => o.Title));
            }
        }

        [Fact]
        public async Task WhenContentContainsOtherBlockTypes_OnlyIncludesHtmlBlocksInHtmlContent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];

            DataBlock contentDataBlock = _dataFixture
                .DefaultDataBlock()
                .WithLatestPublishedVersion(
                    _dataFixture
                        .DefaultDataBlockVersion()
                        .WithReleaseVersion(releaseVersion)
                        .WithCharts([
                            new InfographicChart
                            {
                                Title = "Chart title",
                                FileId = "file-id",
                                Height = 400,
                                Width = 500,
                            },
                        ])
                );

            releaseVersion.GenericContent =
            [
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 1")
                    .WithContentBlocks([
                        _dataFixture.DefaultHtmlBlock().WithBody("<p>Section 1 block 1 content</p>"),
                        _dataFixture
                            .DefaultDataVersionBlockVersionLink()
                            .WithDataBlockVersion(contentDataBlock.LatestPublishedVersion!),
                        _dataFixture.DefaultHtmlBlock().WithBody("<p>Section 1 block 3 content</p>"),
                    ]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 2")
                    .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Section 2 block 1 content</p>")]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 3")
                    .WithContentBlocks([
                        _dataFixture.DefaultEmbedBlockLink().WithEmbedBlock(_dataFixture.DefaultEmbedBlock()),
                    ]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 4")
                    .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Section 4 block 1 content</p>")]),
            ];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                // The expected HTML content does not include non-HTML blocks and headings for sections without HTML blocks are omitted
                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Section 1</h3>
                            <p>Section 1 block 1 content</p>
                            <p>Section 1 block 3 content</p>
                            <h3>Section 2</h3>
                            <p>Section 2 block 1 content</p>
                            <h3>Section 4</h3>
                            <p>Section 4 block 1 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenContentContainsEmptySection_OmitsEmptySectionHeadingInHtmlContent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];

            // Initialise the release version with an empty section headed "Section 1", containing no HTML blocks
            releaseVersion.GenericContent =
            [
                _dataFixture.DefaultContentSection().WithHeading("Section 1").WithContentBlocks([]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 2")
                    .WithContentBlocks([_dataFixture.DefaultHtmlBlock().WithBody("<p>Section 2 block 1 content</p>")]),
            ];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                // The expected HTML content omits "Section 1", as the section is empty
                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Section 2</h3>
                            <p>Section 2 block 1 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenContentContainsHtmlBlockWithEmptyBody_OmitsEmptySectionHeadingInHtmlContent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];

            // Initialise the release version with sections containing HtmlBlocks with a null or empty body.
            // This scenario is not expected in practice, as all published release versions should have non-empty content.
            releaseVersion.GenericContent =
            [
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 1")
                    .WithContentBlocks(
                        _dataFixture
                            .DefaultHtmlBlock()
                            .ForIndex(0, s => s.SetBody(null))
                            .ForIndex(1, s => s.SetBody(string.Empty))
                            .GenerateArray()
                    ),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 2")
                    .WithContentBlocks(
                        _dataFixture
                            .DefaultHtmlBlock()
                            .ForIndex(0, s => s.SetBody("<p>Section 2 block 1 content</p>"))
                            .ForIndex(1, s => s.SetBody(null))
                            .ForIndex(2, s => s.SetBody(string.Empty))
                            .GenerateArray()
                    ),
            ];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                // The expected HTML content omits "Section 1" because it only has empty content.
                // "Section 2" is included because it contains content.
                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Section 2</h3>
                            <p>Section 2 block 1 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenContentContainsComments_RemovesCommentsFromHtmlContent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];

            releaseVersion.GenericContent =
            [
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 1")
                    .WithContentBlocks([
                        _dataFixture
                            .DefaultHtmlBlock()
                            .WithBody(
                                """
                                <p><comment-start name="comment-1"></comment-start>Section 1 block 1 content<comment-end name="comment-1"></comment-end></p>
                                """
                            ),
                        _dataFixture
                            .DefaultHtmlBlock()
                            .WithBody(
                                """
                                <p><commentplaceholder-start name="comment-2"></commentplaceholder-start>Section 1 block 2 content<commentplaceholder-end name="comment-2"></commentplaceholder-end></p>
                                """
                            ),
                        _dataFixture
                            .DefaultHtmlBlock()
                            .WithBody(
                                """
                                <p><resolvedcomment-start name="comment-3"></resolvedcomment-start>Section 1 block 3 content<resolvedcomment-end name="comment-3"></resolvedcomment-end></p>
                                """
                            ),
                    ]),
            ];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Section 1</h3>
                            <p>Section 1 block 1 content</p>
                            <p>Section 1 block 2 content</p>
                            <p>Section 1 block 3 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenContentHasMultipleSectionsAndHtmlBlocks_HtmlContentHasCorrectOrder()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];
            var releaseVersion = release.Versions[0];

            releaseVersion.GenericContent =
            [
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 3")
                    .WithOrder(3)
                    .WithContentBlocks([
                        _dataFixture.DefaultHtmlBlock().WithOrder(3).WithBody("<p>Section 3 block 3 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(1).WithBody("<p>Section 3 block 1 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(2).WithBody("<p>Section 3 block 2 content</p>"),
                    ]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 1")
                    .WithOrder(1)
                    .WithContentBlocks([
                        _dataFixture.DefaultHtmlBlock().WithOrder(1).WithBody("<p>Section 1 block 1 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(3).WithBody("<p>Section 1 block 3 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(2).WithBody("<p>Section 1 block 2 content</p>"),
                    ]),
                _dataFixture
                    .DefaultContentSection()
                    .WithHeading("Section 2")
                    .WithOrder(2)
                    .WithContentBlocks([
                        _dataFixture.DefaultHtmlBlock().WithOrder(2).WithBody("<p>Section 2 block 2 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(1).WithBody("<p>Section 2 block 1 content</p>"),
                        _dataFixture.DefaultHtmlBlock().WithOrder(3).WithBody("<p>Section 2 block 3 content</p>"),
                    ]),
            ];
            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                            <h3>Section 1</h3>
                            <p>Section 1 block 1 content</p>
                            <p>Section 1 block 2 content</p>
                            <p>Section 1 block 3 content</p>
                            <h3>Section 2</h3>
                            <p>Section 2 block 1 content</p>
                            <p>Section 2 block 2 content</p>
                            <p>Section 2 block 3 content</p>
                            <h3>Section 3</h3>
                            <p>Section 3 block 1 content</p>
                            <p>Section 3 block 2 content</p>
                            <p>Section 3 block 3 content</p>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenReleaseVersionHasNoContent_ReturnsSearchableDocumentWithMinimalHtmlContent()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);
            var release = publication.Releases[0];

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                var actual = outcome.AssertRight();

                // The expected HTML content is missing the empty headlines, summary, and generic sections
                var expectedHtmlContent = $"""
                    <html>
                        <head>
                            <title>{publication.Title}</title>
                        </head>
                        <body>
                            <h1>{publication.Title}</h1>
                            <h2>{release.Title}</h2>
                        </body>
                    </html>
                    """;

                Assert.Multiple(GetAssertTrimmedLinesEqual(expectedHtmlContent, actual.HtmlContent));
            }
        }

        [Fact]
        public async Task WhenPublicationDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            const string publicationSlug = "publication-that-does-not-exist";

            await using var context = InMemoryContentDbContext();
            var sut = BuildService(context);

            // Act
            var outcome = await sut.GetLatestReleaseAsSearchableDocument(publicationSlug);

            // Assert
            outcome.AssertNotFound();
        }

        [Fact]
        public async Task WhenReleaseDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            Publication publication = _dataFixture.DefaultPublication().WithTheme(_dataFixture.DefaultTheme());

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                outcome.AssertNotFound();
            }
        }

        [Fact]
        public async Task WhenReleaseHasNoPublishedVersion_ReturnsNotFound()
        {
            // Arrange
            Publication publication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            var contextId = Guid.NewGuid().ToString();
            await using (var context = InMemoryContentDbContext(contextId))
            {
                context.Publications.Add(publication);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryContentDbContext(contextId))
            {
                var sut = BuildService(context);

                // Act
                var outcome = await sut.GetLatestReleaseAsSearchableDocument(publication.Slug);

                // Assert
                outcome.AssertNotFound();
            }
        }

        private static Action[] GetAssertTrimmedLinesEqual(string expectedLines, string actualLines)
        {
            // Trim each line then assert they are the same
            var expectedList = expectedLines.ToLines().Select(line => line.Trim()).ToList();
            var actualList = actualLines.ToLines().Select(line => line.Trim()).ToList();

            return
            [
                () => Assert.Equal(expectedList.Count, actualList.Count),
                .. expectedList
                    .Zip(actualList, (expected, actual) => (Action)(() => Assert.Equal(expected, actual)))
                    .ToArray(),
            ];
        }
    }

    public class GetReleaseSearchableDocumentPublicationsTests : ReleaseSearchableDocumentsServiceTests
    {
        [Fact]
        public async Task WhenPublicationsArePublished_ReturnsPublicationsInSlugOrder()
        {
            // Arrange
            Publication publicationB = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-b")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            // The latest release of this publication is the published one with the latest year
            Publication publicationC = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-c")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ =>
                    [
                        _dataFixture.DefaultRelease(publishedVersions: 1, draftVersion: true, year: 2020),
                        _dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true, year: 2022),
                        _dataFixture.DefaultRelease(publishedVersions: 2, year: 2021),
                    ]
                );

            Publication publicationA = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-a")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = await SeedDatabase([publicationB, publicationC, publicationA]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId);

            // Assert
            ReleaseSearchableDocumentPublicationDto[] expected =
            [
                new()
                {
                    PublicationId = publicationA.Id,
                    PublicationSlug = "publication-a",
                    LatestReleaseId = publicationA.Releases[0].Id,
                    LatestReleaseSlug = publicationA.Releases[0].Slug,
                },
                new()
                {
                    PublicationId = publicationB.Id,
                    PublicationSlug = "publication-b",
                    LatestReleaseId = publicationB.Releases[0].Id,
                    LatestReleaseSlug = publicationB.Releases[0].Slug,
                },
                new()
                {
                    PublicationId = publicationC.Id,
                    PublicationSlug = "publication-c",
                    LatestReleaseId = publicationC.Releases[2].Id,
                    LatestReleaseSlug = publicationC.Releases[2].Slug,
                },
            ];

            Assert.Equal(expected, actual);
        }

        [Fact]
        public async Task WhenSomePublicationsAreUnpublished_ReturnsOnlyPublishedPublications()
        {
            // Arrange
            Publication publishedPublication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication unpublishedPublication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            Publication publicationWithoutReleases = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme());

            var contextId = await SeedDatabase([
                publishedPublication,
                unpublishedPublication,
                publicationWithoutReleases,
            ]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId);

            // Assert
            var actualPublication = Assert.Single(actual);
            Assert.Equal(publishedPublication.Id, actualPublication.PublicationId);
        }

        [Fact]
        public async Task WhenSomePublicationsAreSuperseded_ReturnsOnlyPublicationsNotSupersededByAPublishedPublication()
        {
            // Arrange
            Publication publishedSupersedingPublication = _dataFixture
                .DefaultPublication()
                .WithSlug("published-superseding-publication")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication unpublishedSupersedingPublication = _dataFixture
                .DefaultPublication()
                .WithSlug("unpublished-superseding-publication")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            // Archived, because the publication superseding it is published
            Publication supersededPublication = _dataFixture
                .DefaultPublication()
                .WithSlug("superseded-publication")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithSupersededBy(publishedSupersedingPublication)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            // Not archived yet, because the publication superseding it is not published
            Publication publicationWithUnpublishedSuperseding = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-with-unpublished-superseding")
                .WithTheme(_dataFixture.DefaultTheme())
                .WithSupersededBy(unpublishedSupersedingPublication)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = await SeedDatabase([
                publishedSupersedingPublication,
                unpublishedSupersedingPublication,
                supersededPublication,
                publicationWithUnpublishedSuperseding,
            ]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId);

            // Assert
            Assert.Equal(
                [publicationWithUnpublishedSuperseding.Id, publishedSupersedingPublication.Id],
                actual.Select(p => p.PublicationId)
            );
        }

        [Fact]
        public async Task WhenPublicationsAreSupersededByTheSamePublishedPublication_ReturnsTheSupersedingPublicationOnce()
        {
            // Arrange
            Publication supersedingPublication = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication supersededPublication1 = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithSupersededBy(supersedingPublication)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication supersededPublication2 = _dataFixture
                .DefaultPublication()
                .WithTheme(_dataFixture.DefaultTheme())
                .WithSupersededBy(supersedingPublication)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = await SeedDatabase([
                supersedingPublication,
                supersededPublication1,
                supersededPublication2,
            ]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId);

            // Assert
            var actualPublication = Assert.Single(actual);
            Assert.Equal(supersedingPublication.Id, actualPublication.PublicationId);
        }

        [Fact]
        public async Task WhenThemeIdIsProvided_ReturnsOnlyPublishedPublicationsOfThatTheme()
        {
            // Arrange
            var (theme, otherTheme) = _dataFixture.DefaultTheme().GenerateTuple2();

            Publication publicationB = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-b")
                .WithTheme(theme)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication publicationA = _dataFixture
                .DefaultPublication()
                .WithSlug("publication-a")
                .WithTheme(theme)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication unpublishedPublication = _dataFixture
                .DefaultPublication()
                .WithTheme(theme)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 0, draftVersion: true)]);

            Publication supersededPublication = _dataFixture
                .DefaultPublication()
                .WithTheme(theme)
                .WithSupersededBy(publicationA)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            Publication otherThemePublication = _dataFixture
                .DefaultPublication()
                .WithTheme(otherTheme)
                .WithReleases(_ => [_dataFixture.DefaultRelease(publishedVersions: 1)]);

            var contextId = await SeedDatabase([
                publicationB,
                publicationA,
                unpublishedPublication,
                supersededPublication,
                otherThemePublication,
            ]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId, theme.Id);

            // Assert
            Assert.Equal([publicationA.Id, publicationB.Id], actual.Select(p => p.PublicationId));
        }

        [Fact]
        public async Task WhenNoPublications_ReturnsEmpty()
        {
            // Arrange
            var contextId = await SeedDatabase([]);

            // Act
            var actual = await GetReleaseSearchableDocumentPublications(contextId);

            // Assert
            Assert.Empty(actual);
        }

        private static async Task<string> SeedDatabase(IEnumerable<Publication> publications)
        {
            var contextId = Guid.NewGuid().ToString();
            await using var context = InMemoryContentDbContext(contextId);
            context.Publications.AddRange(publications);
            await context.SaveChangesAsync();
            return contextId;
        }

        private static async Task<ReleaseSearchableDocumentPublicationDto[]> GetReleaseSearchableDocumentPublications(
            string contextId,
            Guid? themeId = null
        )
        {
            await using var context = InMemoryContentDbContext(contextId);
            var sut = BuildService(context);
            return await sut.GetReleaseSearchableDocumentPublications(themeId);
        }
    }

    private static ReleaseSearchableDocumentsService BuildService(ContentDbContext contentDbContext) =>
        new(contentDbContext);
}
