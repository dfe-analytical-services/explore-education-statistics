#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Repository;

public class FootnoteRepositoryTests
{
    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task GetFootnotesForSelection()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .ForIndex(0, s =>
                        s.SetFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                            .SetIndicatorGroups(
                                _fixture
                                    .DefaultIndicatorGroup()
                                    .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                                    .GenerateList(1)
                            )
                    )
                    .GenerateList(2)
            )
            .GenerateList();

        var subject1 = releaseSubjects[0].Subject;
        var subject2 = releaseSubjects[1].Subject;

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to subject 1").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetContent("Applies to subject 1 filter 1").SetFilters(ListOf(subject1.Filters[0])))
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 filter 2 group 1")
                    .SetFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 3 group 1 item 1")
                    .SetFilterItems(ListOf(subject1.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1")
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            // Footnote applies to subject 1 filter 1
            // and subject 1 filter 2 group 1
            // and subject 1 filter 3 group 1 item 1
            // and subject 1 indicator 1
            .ForIndex(5, s =>
                s.SetContent("Applies to multiple attributes of subject 1")
                    .SetFilters(ListOf(subject1.Filters[0]))
                    .SetFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0]))
                    .SetFilterItems(ListOf(subject1.Filters[2].FilterGroups[0].FilterItems[0]))
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(6, s => s.SetContent("Applies to subject 2").SetSubjects(ListOf(subject2)))
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Filter.AddRange(subject1.Filters);
            context.IndicatorGroup.Add(subject1.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            //  Get the footnotes applying to subject 1 or any of its filter items or indicators
            var filter1Group1Item1Id = subject1.Filters[0].FilterGroups[0].FilterItems[0].Id;
            var filter2Group1Item1Id = subject1.Filters[1].FilterGroups[0].FilterItems[0].Id;
            var filter3Group1Item1Id = subject1.Filters[2].FilterGroups[0].FilterItems[0].Id;
            var indicatorGroup1Item1Id = subject1.IndicatorGroups[0].Indicators[0].Id;

            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject1.Id,
                filterItemIds: ListOf(filter1Group1Item1Id, filter2Group1Item1Id, filter3Group1Item1Id),
                indicatorIds: ListOf(indicatorGroup1Item1Id)
            );

            // Check that only footnotes applying to subject 1 or any of its filter items or indicators are returned
            Assert.Equal(6, results.Count);

            // Footnote applies to the requested subject
            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to subject 1", results[0].Content);

            // Footnote applies to a requested filter item via its filter
            Assert.Equal(footnotes[1].Id, results[1].Id);
            Assert.Equal("Applies to subject 1 filter 1", results[1].Content);

            // Footnote applies to a requested filter item via its filter group
            Assert.Equal(footnotes[2].Id, results[2].Id);
            Assert.Equal("Applies to subject 1 filter 2 group 1", results[2].Content);

            // Footnote applies to a requested filter item
            Assert.Equal(footnotes[3].Id, results[3].Id);
            Assert.Equal("Applies to subject 1 filter 3 group 1 item 1", results[3].Content);

            // Footnote applies to a requested indicator
            Assert.Equal(footnotes[4].Id, results[4].Id);
            Assert.Equal("Applies to subject 1 indicator 1", results[4].Content);

            // Footnote applies to a various criteria related to the requested filter items and indicators
            Assert.Equal(footnotes[5].Id, results[5].Id);
            Assert.Equal("Applies to multiple attributes of subject 1", results[5].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FilterBySubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(1))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .GenerateList(1)
                    )
                    .GenerateList(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        // Set up a release with footnotes that apply to either subject 1 or subject 2 but not both
        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to subject 1").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetContent("Applies to subject 2").SetSubjects(ListOf(subject2)))
            .ForIndex(2, s => s.SetContent("Applies to subject 1 filter 1").SetFilters(subject1.Filters))
            .ForIndex(3, s => s.SetContent("Applies to subject 2 filter 1").SetFilters(subject2.Filters))
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 filter 1 group 1")
                    .SetFilterGroups(ListOf(subject1.Filters[0].FilterGroups[0]))
            )
            .ForIndex(5, s =>
                s.SetContent("Applies to subject 2 filter 1 group 1")
                    .SetFilterGroups(ListOf(subject2.Filters[0].FilterGroups[0]))
            )
            .ForIndex(6, s =>
                s.SetContent("Applies to subject 1 filter 1 group 1 item 1")
                    .SetFilterItems(ListOf(subject1.Filters[0].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(7, s =>
                s.SetContent("Applies to subject 2 filter 1 group 1 item 1")
                    .SetFilterItems(ListOf(subject2.Filters[0].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(8, s =>
                s.SetContent("Applies to subject 1 indicator 1")
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(9, s =>
                s.SetContent("Applies to subject 2 indicator 1")
                    .SetIndicators(ListOf(subject2.IndicatorGroups[0].Indicators[0]))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.IndicatorGroup.AddRange(subject1.IndicatorGroups[0], subject2.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.Footnote.AddRange(footnotes);
            context.ReleaseSubject.AddRange(releaseSubjects);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // This test makes sure that all footnotes which apply exclusively to subjects other than the one
            // requested are excluded

            //  Get the footnotes applying to subject 1 or any of its filter items or indicators
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject1.Id,
                filterItemIds: ListOf(subject1.Filters[0].FilterGroups[0].FilterItems[0].Id),
                indicatorIds: ListOf(subject1.IndicatorGroups[0].Indicators[0].Id)
            );

            // Check that only footnotes applying to subject 1 or any of its filter items or indicators are returned
            // and that all footnotes applying to subject 2 are excluded
            Assert.Equal(5, results.Count);

            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to subject 1", results[0].Content);

            Assert.Equal(footnotes[2].Id, results[1].Id);
            Assert.Equal("Applies to subject 1 filter 1", results[1].Content);

            // Footnote applies to a requested filter item via its filter group
            Assert.Equal(footnotes[4].Id, results[2].Id);
            Assert.Equal("Applies to subject 1 filter 1 group 1", results[2].Content);

            // Footnote applies to a requested filter item via its filter group
            Assert.Equal(footnotes[6].Id, results[3].Id);
            Assert.Equal("Applies to subject 1 filter 1 group 1 item 1", results[3].Content);

            Assert.Equal(footnotes[8].Id, results[4].Id);
            Assert.Equal("Applies to subject 1 indicator 1", results[4].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FilterByFiltersAndIndicators()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 2).GenerateList(1))
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(2))
                            .GenerateList(1)
                    )
            )
            .Generate();

        var filter = releaseSubject.Subject.Filters[0];
        var indicatorGroup = releaseSubject.Subject.IndicatorGroups[0];

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to filter 1").SetFilters(ListOf(filter)))
            .ForIndex(1, s =>
                s.SetContent("Applies to filter 1 group 1").SetFilterGroups(ListOf(filter.FilterGroups[0]))
            )
            .ForIndex(2, s =>
                s.SetContent("Applies to filter item 1").SetFilterItems(ListOf(filter.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to filter item 2").SetFilterItems(ListOf(filter.FilterGroups[0].FilterItems[1]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to indicator 1").SetIndicators(ListOf(indicatorGroup.Indicators[0]))
            )
            .ForIndex(5, s =>
                s.SetContent("Applies to indicator 2").SetIndicators(ListOf(indicatorGroup.Indicators[1]))
            )
            .ForIndex(6, s =>
                s.SetContent("Applies to filter 1 and indicator 1")
                    .SetFilters(ListOf(filter))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[0]))
            )
            .ForIndex(7, s =>
                s.SetContent("Applies to filter 1 and indicator 2")
                    .SetFilters(ListOf(filter))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[1]))
            )
            .ForIndex(8, s =>
                s.SetContent("Applies to filter 1 group 1 and indicator 1")
                    .SetFilterGroups(ListOf(filter.FilterGroups[0]))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[0]))
            )
            .ForIndex(9, s =>
                s.SetContent("Applies to filter 1 group 1 and indicator 2")
                    .SetFilterGroups(ListOf(filter.FilterGroups[0]))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[1]))
            )
            .ForIndex(10, s =>
                s.SetContent("Applies to filter item 1 and indicator 1")
                    .SetFilterItems(ListOf(filter.FilterGroups[0].FilterItems[0]))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[0]))
            )
            .ForIndex(11, s =>
                s.SetContent("Applies to filter item 1 and indicator 2")
                    .SetFilterItems(ListOf(filter.FilterGroups[0].FilterItems[0]))
                    .SetIndicators(ListOf(indicatorGroup.Indicators[1]))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Filter.Add(filter);
            context.IndicatorGroup.Add(indicatorGroup);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubject);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            //  Get the footnotes applying to filter item 1 and indicator 1
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: releaseSubject.SubjectId,
                filterItemIds: ListOf(filter.FilterGroups[0].FilterItems[0].Id),
                indicatorIds: ListOf(indicatorGroup.Indicators[0].Id)
            );

            // Check that only footnotes applying to filter item 1, or indicator 1
            // are returned.

            // Any footnotes applying to filter item 2 or only to indicator 2 should be excluded
            Assert.Equal(7, results.Count);

            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to filter 1", results[0].Content);

            Assert.Equal(footnotes[1].Id, results[1].Id);
            Assert.Equal("Applies to filter 1 group 1", results[1].Content);

            Assert.Equal(footnotes[2].Id, results[2].Id);
            Assert.Equal("Applies to filter item 1", results[2].Content);

            Assert.Equal(footnotes[4].Id, results[3].Id);
            Assert.Equal("Applies to indicator 1", results[3].Content);

            Assert.Equal(footnotes[6].Id, results[4].Id);
            Assert.Equal("Applies to filter 1 and indicator 1", results[4].Content);

            Assert.Equal(footnotes[8].Id, results[5].Id);
            Assert.Equal("Applies to filter 1 group 1 and indicator 1", results[5].Content);

            Assert.Equal(footnotes[10].Id, results[6].Id);
            Assert.Equal("Applies to filter item 1 and indicator 1", results[6].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FilterByFilterItems()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 3).GenerateList(3))
            )
            .Generate();

        var (filter1, filter2, filter3) = releaseSubject.Subject.Filters.ToTuple3();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to filter 1").SetFilters(ListOf(filter1)))
            .ForIndex(1, s => s.SetContent("Applies to filter 3").SetFilters(ListOf(filter3)))
            .ForIndex(2, s => s.SetContent("Applies to filter 1 and filter 3").SetFilters(ListOf(filter1, filter3)))
            .ForIndex(3, s =>
                s.SetContent("Applies to filter 1 and filter 3 group 1")
                    .SetFilters(ListOf(filter1))
                    .SetFilterGroups(ListOf(filter3.FilterGroups[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to filter 3 and filter 1 group 1")
                    .SetFilters(ListOf(filter3))
                    .SetFilterGroups(ListOf(filter1.FilterGroups[0]))
            )
            .ForIndex(5, s =>
                s.SetContent("Applies to filter 1 and filter 3 group item 1")
                    .SetFilters(ListOf(filter1))
                    .SetFilterItems(ListOf(filter3.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(6, s =>
                s.SetContent("Applies to filter 3 and filter 1 group item 1")
                    .SetFilters(ListOf(filter3))
                    .SetFilterItems(ListOf(filter1.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(7, s =>
                s.SetContent("Applies to filter 1 group 1").SetFilterGroups(ListOf(filter1.FilterGroups[0]))
            )
            .ForIndex(8, s =>
                s.SetContent("Applies to filter 3 group 1").SetFilterGroups(ListOf(filter3.FilterGroups[0]))
            )
            .ForIndex(9, s =>
                s.SetContent("Applies to filter 1 group 1 and filter 1 group 1 item 1")
                    .SetFilterGroups(ListOf(filter1.FilterGroups[0]))
                    .SetFilterItems(ListOf(filter1.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(10, s =>
                s.SetContent("Applies to filter 1 group 1 and filter 3 group 1 item 1")
                    .SetFilterGroups(ListOf(filter1.FilterGroups[0]))
                    .SetFilterItems(ListOf(filter3.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(11, s =>
                s.SetContent("Applies to filter 3 group 1 and filter 1 group 1 item 1")
                    .SetFilterGroups(ListOf(filter3.FilterGroups[0]))
                    .SetFilterItems(ListOf(filter1.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(12, s =>
                s.SetContent("Applies to filter 3 group 1 and filter 3 group 1 item 1")
                    .SetFilterGroups(ListOf(filter3.FilterGroups[0]))
                    .SetFilterItems(ListOf(filter3.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(13, s =>
                s.SetContent("Applies to filter 1 group 1 item 1")
                    .SetFilterItems(ListOf(filter1.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(14, s =>
                s.SetContent("Applies to filter 1 group 1 item 3")
                    .SetFilterItems(ListOf(filter1.FilterGroups[0].FilterItems[2]))
            )
            .ForIndex(15, s =>
                s.SetContent("Applies to filter 3 group 1 item 1")
                    .SetFilterItems(ListOf(filter3.FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(16, s =>
                s.SetContent("Applies to filter 1 group 1 item 1 and filter 1 group 1 item 3")
                    .SetFilterItems(
                        ListOf(filter1.FilterGroups[0].FilterItems[0], filter1.FilterGroups[0].FilterItems[2])
                    )
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Filter.AddRange(filter1, filter2, filter3);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubject);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // Get the footnotes applying to filter 1 group 1 item 1 or filter 1 group 1 item 2
            // or the filter item id's of filter 2
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: releaseSubject.SubjectId,
                filterItemIds: ListOf(
                    filter1.FilterGroups[0].FilterItems[0].Id,
                    filter1.FilterGroups[0].FilterItems[1].Id,
                    filter2.FilterGroups[0].FilterItems[0].Id,
                    filter2.FilterGroups[0].FilterItems[1].Id
                ),
                indicatorIds: ListOf<Guid>()
            );

            // Check that only footnotes applying to filter 1 group 1 item 1 are returned.

            // No footnotes apply to filter 1 group 1 item 2 or to the filter items of filter 2 but
            // including their additional id's in the parameter shouldn't alter the result.

            // The footnotes which apply only to filter 3, filter 3 group 1 item 1, or filter 3 group 1 item 1
            // should be excluded.
            Assert.Equal(12, results.Count);

            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to filter 1", results[0].Content);

            Assert.Equal(footnotes[2].Id, results[1].Id);
            Assert.Equal("Applies to filter 1 and filter 3", results[1].Content);

            Assert.Equal(footnotes[3].Id, results[2].Id);
            Assert.Equal("Applies to filter 1 and filter 3 group 1", results[2].Content);

            Assert.Equal(footnotes[4].Id, results[3].Id);
            Assert.Equal("Applies to filter 3 and filter 1 group 1", results[3].Content);

            Assert.Equal(footnotes[5].Id, results[4].Id);
            Assert.Equal("Applies to filter 1 and filter 3 group item 1", results[4].Content);

            Assert.Equal(footnotes[6].Id, results[5].Id);
            Assert.Equal("Applies to filter 3 and filter 1 group item 1", results[5].Content);

            Assert.Equal(footnotes[7].Id, results[6].Id);
            Assert.Equal("Applies to filter 1 group 1", results[6].Content);

            Assert.Equal(footnotes[9].Id, results[7].Id);
            Assert.Equal("Applies to filter 1 group 1 and filter 1 group 1 item 1", results[7].Content);

            Assert.Equal(footnotes[10].Id, results[8].Id);
            Assert.Equal("Applies to filter 1 group 1 and filter 3 group 1 item 1", results[8].Content);

            Assert.Equal(footnotes[11].Id, results[9].Id);
            Assert.Equal("Applies to filter 3 group 1 and filter 1 group 1 item 1", results[9].Content);

            Assert.Equal(footnotes[13].Id, results[10].Id);
            Assert.Equal("Applies to filter 1 group 1 item 1", results[10].Content);

            Assert.Equal(footnotes[16].Id, results[11].Id);
            Assert.Equal("Applies to filter 1 group 1 item 1 and filter 1 group 1 item 3", results[11].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FilterByIndicators()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(3))
                            .GenerateList(1)
                    )
            )
            .Generate();

        var indicatorGroup = releaseSubject.Subject.IndicatorGroups[0];

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s =>
                s.SetContent("Applies to indicator 1").SetIndicators(ListOf(indicatorGroup.Indicators[0]))
            )
            .ForIndex(1, s =>
                s.SetContent("Applies to indicator 3").SetIndicators(ListOf(indicatorGroup.Indicators[2]))
            )
            .ForIndex(2, s =>
                s.SetContent("Applies to indicator 1 and indicator 3")
                    .SetIndicators(ListOf(indicatorGroup.Indicators[0], indicatorGroup.Indicators[2]))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.IndicatorGroup.Add(indicatorGroup);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubject);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            //  Get the footnotes applying to indicator 1 or indicator 2
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: releaseSubject.SubjectId,
                filterItemIds: ListOf<Guid>(),
                indicatorIds: ListOf(indicatorGroup.Indicators[0].Id, indicatorGroup.Indicators[1].Id)
            );

            // Check that only footnotes applying to indicator 1 are returned.
            // No footnotes apply to indicator 2 but including its id in the parameter shouldn't alter the result.
            // The footnote which applies only to indicator 3 should be excluded.
            Assert.Equal(2, results.Count);

            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to indicator 1", results[0].Content);

            Assert.Equal(footnotes[2].Id, results[1].Id);
            Assert.Equal("Applies to indicator 1 and indicator 3", results[1].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FootnotesApplyToMultipleSubjects()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .GenerateList(1)
                    )
                    .GenerateList(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        // Set up a release with footnotes that apply to both subject 1 and subject 2
        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s =>
                s.SetContent("Applies to subject 1 and subject 2").SetSubjects(ListOf(subject1, subject2))
            )
            // Footnote applies to subject 1 filter 1
            // and subject 2 filter 1
            // and subject 2 filter 2 group 1
            // and subject 2 filter 3 group 1 item 1
            .ForIndex(1, s =>
                s.SetContent("Applies to s1f1 s2f1 s2f2g1 s2f3g1i1")
                    .SetFilters(ListOf(subject1.Filters[0], subject2.Filters[0]))
                    .SetFilterGroups(ListOf(subject2.Filters[1].FilterGroups[0]))
                    .SetFilterItems(ListOf(subject2.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 indicator 1 and subject 2 filter 1")
                    .SetFilters(ListOf(subject2.Filters[0]))
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 1 and subject 2 indicator 1")
                    .SetFilters(ListOf(subject1.Filters[0]))
                    .SetIndicators(ListOf(subject2.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1 and subject 2 indicator 1")
                    .SetIndicators(
                        ListOf(subject1.IndicatorGroups[0].Indicators[0], subject2.IndicatorGroups[0].Indicators[0])
                    )
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.IndicatorGroup.AddRange(subject1.IndicatorGroups[0], subject2.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // This test makes sure that applying footnotes to more than one subject doesn't exclude them from the
            // result.

            // Get the footnotes applying to subject 1 or any of its filter items or indicators
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject1.Id,
                filterItemIds: ListOf(subject1.Filters[0].FilterGroups[0].FilterItems[0].Id),
                indicatorIds: ListOf(subject1.IndicatorGroups[0].Indicators[0].Id)
            );

            // Check that all of the footnotes are returned even though they have also been applied to subject 2
            Assert.Equal(5, results.Count);

            // Footnote applies to the requested subject as well as another subject
            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to subject 1 and subject 2", results[0].Content);

            // Footnote applies to a requested filter item via its filter as well as another subject's filter,
            // filter group, and filter item
            Assert.Equal(footnotes[1].Id, results[1].Id);
            Assert.Equal("Applies to s1f1 s2f1 s2f2g1 s2f3g1i1", results[1].Content);

            // Footnote applies to a requested indicator as well as another subject's filter
            Assert.Equal(footnotes[2].Id, results[2].Id);
            Assert.Equal("Applies to subject 1 indicator 1 and subject 2 filter 1", results[2].Content);

            // Footnote applies to a requested filter via its filter item as well as another subject's indicator
            Assert.Equal(footnotes[3].Id, results[3].Id);
            Assert.Equal("Applies to subject 1 filter 1 and subject 2 indicator 1", results[3].Content);

            // Footnote applies to a requested indicator as well as another subject's indicator
            Assert.Equal(footnotes[4].Id, results[4].Id);
            Assert.Equal("Applies to subject 1 indicator 1 and subject 2 indicator 1", results[4].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_FilterByEmptyListOfFiltersAndIndicators()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .ForIndex(0, s =>
                        s.SetFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                            .SetIndicatorGroups(
                                _fixture
                                    .DefaultIndicatorGroup()
                                    .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                                    .GenerateList(1)
                            )
                    )
                    .GenerateList(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to subject 1").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetContent("Applies to subject 1 filter 1").SetFilters(ListOf(subject1.Filters[0])))
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 filter 2 group 1")
                    .SetFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 3 group 1 item 1")
                    .SetFilterItems(ListOf(subject1.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1")
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(5, s => s.SetContent("Applies to subject 2").SetSubjects(ListOf(subject2)))
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.Filter.AddRange(subject1.Filters);
            context.IndicatorGroup.Add(subject1.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            //  Get footnotes applying directly to subject 1 using empty lists of filter item and indicator id's
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject1.Id,
                filterItemIds: ListOf<Guid>(),
                indicatorIds: ListOf<Guid>()
            );

            // Check that only the footnotes which apply directly to subject 1 are returned
            // Other footnotes related to subject 1 should be ignored as no filter items or indicators were requested
            Assert.Single(results);

            Assert.Equal(footnotes[0].Id, results[0].Id);
            Assert.Equal("Applies to subject 1", results[0].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_IgnoresFootnotesUnrelatedToRelease()
    {
        // Create one release with footnotes and another without
        var releaseVersions = _fixture.DefaultStatsReleaseVersion().GenerateList(2);

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersions(releaseVersions)
            .ForIndex(0, s =>
                s.SetSubject(
                    _fixture
                        .DefaultSubject()
                        .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                        .WithIndicatorGroups(
                            _fixture
                                .DefaultIndicatorGroup()
                                .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                                .GenerateList(1)
                        )
                )
            )
            .GenerateList();

        var subject = releaseSubjects[0].Subject;

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersions[0])
            .ForIndex(0, s => s.SetContent("Applies to subject 1").SetSubjects(ListOf(subject)))
            .ForIndex(1, s => s.SetContent("Applies to subject 1 filter 1").SetFilters(ListOf(subject.Filters[0])))
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 filter 2 group 1")
                    .SetFilterGroups(ListOf(subject.Filters[1].FilterGroups[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 3 group 1 item 1")
                    .SetFilterItems(ListOf(subject.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1")
                    .SetIndicators(ListOf(subject.IndicatorGroups[0].Indicators[0]))
            )
            .GenerateList();
        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersions);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // This test covers a case where a subject is shared by multiple releases. It makes sure that when other
            // releases have footnotes for the subject, that there's no way of retrieving those footnotes that
            // belong to other releases by specifying the subject id and filter item and indicator id's of the subject.

            var filter1Group1Item1Id = subject.Filters[0].FilterGroups[0].FilterItems[0].Id;
            var filter2Group1Item1Id = subject.Filters[1].FilterGroups[0].FilterItems[0].Id;
            var filter3Group1Item1Id = subject.Filters[2].FilterGroups[0].FilterItems[0].Id;
            var indicatorGroup1Item1Id = subject.IndicatorGroups[0].Indicators[0].Id;

            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersions[1].Id, // release 2 has no footnotes
                subjectId: subject.Id,
                filterItemIds: ListOf(filter1Group1Item1Id, filter2Group1Item1Id, filter3Group1Item1Id),
                indicatorIds: ListOf(indicatorGroup1Item1Id)
            );

            // Check that no footnotes are returned even though subject 1 has footnotes for a different release
            Assert.Empty(results);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_IgnoresRequestedFilterItemsAndIndicatorsUnrelatedToSubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .ForIndex(0, s =>
                        s.SetFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                    )
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .GenerateList(1)
                    )
                    .Generate(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to subject 1").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetContent("Applies to subject 1 filter 1").SetFilters(ListOf(subject1.Filters[0])))
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 filter 2 group 1")
                    .SetFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 3 group 1 item 1")
                    .SetFilterItems(ListOf(subject1.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1")
                    .SetIndicators(ListOf(subject1.IndicatorGroups[0].Indicators[0]))
            )
            .ForIndex(5, s => s.SetContent("Applies to subject 2").SetSubjects(ListOf(subject2)))
            .ForIndex(6, s =>
                s.SetContent("Applies to subject 2 indicator 1")
                    .SetIndicators(ListOf(subject2.IndicatorGroups[0].Indicators[0]))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.Filter.AddRange(subject1.Filters);
            context.IndicatorGroup.AddRange(subject1.IndicatorGroups[0], subject2.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // Get footnotes applying to subject 2
            // but also include filter item and indicator id's from subject 1
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject2.Id,
                filterItemIds: ListOf(
                    subject1.Filters[0].FilterGroups[0].FilterItems[0].Id, // subject 1
                    subject1.Filters[1].FilterGroups[0].FilterItems[0].Id, // subject 1
                    subject1.Filters[2].FilterGroups[0].FilterItems[0].Id // subject 1
                ),
                indicatorIds: ListOf(
                    subject1.IndicatorGroups[0].Indicators[0].Id, // subject 1
                    subject2.IndicatorGroups[0].Indicators[0].Id // subject 2
                )
            );

            // Check that only the footnotes which apply to subject 2 are returned
            // The filter item and indicator id's related to subject 1 should have been ignored
            // Footnotes applying to subject 1 should be excluded
            Assert.Equal(2, results.Count);

            Assert.Equal(footnotes[5].Id, results[0].Id);
            Assert.Equal("Applies to subject 2", results[0].Content);

            Assert.Equal(footnotes[6].Id, results[1].Id);
            Assert.Equal("Applies to subject 2 indicator 1", results[1].Content);
        }
    }

    [Fact]
    public async Task GetFootnotesForSelection_IgnoresRequestedFilterItemsAndIndicatorsLinkedToFootnoteForAnotherSubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(1))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .GenerateList(1)
                    )
                    .Generate(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applies to subject 2").SetSubjects(ListOf(subject2)))
            .ForIndex(1, s =>
                s.SetContent("Applies to subject 1 filter 1 and subject 2 filter 1")
                    .SetFilters(ListOf(subject1.Filters[0], subject2.Filters[0]))
            )
            .ForIndex(2, s =>
                s.SetContent("Applies to subject 1 filter 1 group 1 and subject 2 filter 1 group 1")
                    .SetFilterGroups(ListOf(subject1.Filters[0].FilterGroups[0], subject2.Filters[0].FilterGroups[0]))
            )
            .ForIndex(3, s =>
                s.SetContent("Applies to subject 1 filter 1 group 1 item 1 and subject 2 filter 1 group 1 item 1")
                    .SetFilterItems(
                        ListOf(
                            subject1.Filters[0].FilterGroups[0].FilterItems[0],
                            subject2.Filters[0].FilterGroups[0].FilterItems[0]
                        )
                    )
            )
            .ForIndex(4, s =>
                s.SetContent("Applies to subject 1 indicator 1 and subject 2 indicator 1")
                    .SetIndicators(
                        ListOf(subject1.IndicatorGroups[0].Indicators[0], subject2.IndicatorGroups[0].Indicators[0])
                    )
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.Filter.AddRange(subject1.Filters.Concat(subject2.Filters));
            context.IndicatorGroup.AddRange(subject1.IndicatorGroups[0], subject2.IndicatorGroups[0]);
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            // Get footnotes applying to subject 2 but only include filter item and indicator id's from subject 1
            var results = await GetFootnotesForFilterItemsAndIndicators(
                context,
                releaseVersionId: releaseVersion.Id,
                subjectId: subject2.Id,
                filterItemIds: ListOf(subject1.Filters[0].FilterGroups[0].FilterItems[0].Id),
                indicatorIds: ListOf(subject1.IndicatorGroups[0].Indicators[0].Id)
            );

            // Footnotes linked to subject 2 data should not be matched by the links they also have to subject 1 data
            var result = Assert.Single(results);
            Assert.Equal(footnotes[0].Id, result.Id);
        }
    }

    [Fact]
    public async Task GetFootnotes_MapsAllCriteria()
    {
        var releaseVersions = _fixture.DefaultStatsReleaseVersion().GenerateList(2);

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersions[0])
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
                    .Generate(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersions[0])
            .WithContent("Applies to all criteria")
            .WithSubjects(ListOf(subject1, subject2))
            .WithFilters(ListOf(subject1.Filters[0], subject2.Filters[0]))
            .WithFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0], subject2.Filters[1].FilterGroups[0]))
            .WithFilterItems(
                ListOf(
                    subject1.Filters[2].FilterGroups[0].FilterItems[0],
                    subject2.Filters[2].FilterGroups[0].FilterItems[0]
                )
            )
            .WithIndicators(
                ListOf(subject1.IndicatorGroups[0].Indicators[0], subject2.IndicatorGroups[0].Indicators[0])
            )
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersions);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetFootnotes(releaseVersions[0].Id);

            Assert.Single(results);

            Assert.Equal("Applies to all criteria", results[0].Content);

            Assert.Equal(releaseVersions[0].Id, results[0].ReleaseVersionId);

            var footnoteSubjects = results[0].Subjects.ToList();

            Assert.Equal(2, footnoteSubjects.Count);
            Assert.Equal(subject1.Id, footnoteSubjects[0].SubjectId);
            Assert.Equal(subject2.Id, footnoteSubjects[1].SubjectId);

            var footnoteFilters = results[0].Filters.ToList();

            Assert.Equal(2, footnoteSubjects.Count);
            Assert.Equal(subject1.Id, footnoteFilters[0].SubjectId);
            Assert.Equal(subject2.Id, footnoteFilters[1].SubjectId);

            var footnoteFilterGroups = results[0].FilterGroups.ToList();

            Assert.Equal(2, footnoteFilterGroups.Count);
            Assert.Equal(subject1.Id, footnoteFilterGroups[0].SubjectId);
            Assert.Equal(subject2.Id, footnoteFilterGroups[1].SubjectId);

            var footnoteFilterItems = results[0].FilterItems.ToList();

            Assert.Equal(2, footnoteFilterItems.Count);
            Assert.Equal(subject1.Id, footnoteFilterItems[0].SubjectId);
            Assert.Equal(subject2.Id, footnoteFilterItems[1].SubjectId);

            var footnoteIndicators = results[0].Indicators.ToList();

            Assert.Equal(2, footnoteIndicators.Count);
            Assert.Equal(subject1.Id, footnoteIndicators[0].SubjectId);
            Assert.Equal(subject2.Id, footnoteIndicators[1].SubjectId);
        }
    }

    [Fact]
    public async Task GetFootnotes_FiltersByRelease()
    {
        var (releaseVersion1, releaseVersion2) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .ForRange(..2, s => s.SetReleaseVersion(releaseVersion1))
            .ForIndex(2, s => s.SetReleaseVersion(releaseVersion2))
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
                    .Generate(3)
            )
            .GenerateList();

        var (release1Subject1, release1Subject2, release2Subject) = GetSubjectsTuple3(releaseSubjects);

        var footnotes = _fixture
            .DefaultFootnote()
            .ForIndex(0, s =>
                s.SetReleaseVersion(releaseVersion1)
                    .SetOrder(0)
                    .SetContent("Applied to release 1 subject 1")
                    .SetSubjects(ListOf(release1Subject1))
            )
            .ForIndex(1, s =>
                s.SetReleaseVersion(releaseVersion1)
                    .SetOrder(1)
                    .SetContent("Applied to release 1 subject 2")
                    .SetSubjects(ListOf(release1Subject2))
            )
            .ForIndex(2, s =>
                s.SetReleaseVersion(releaseVersion2)
                    .SetContent("Applied to release 2 subject")
                    .SetSubjects(ListOf(release2Subject))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion1, releaseVersion2);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetFootnotes(releaseVersion1.Id);

            Assert.Equal(2, results.Count);

            Assert.Equal("Applied to release 1 subject 1", results[0].Content);

            Assert.Equal(releaseVersion1.Id, results[0].ReleaseVersionId);

            var footnote1Subjects = results[0].Subjects.ToList();

            Assert.Single(footnote1Subjects);
            Assert.Equal(release1Subject1.Id, footnote1Subjects[0].SubjectId);

            Assert.Equal("Applied to release 1 subject 2", results[1].Content);

            Assert.Equal(releaseVersion1.Id, results[1].ReleaseVersionId);

            var footnote2Subjects = results[1].Subjects.ToList();
            Assert.Single(footnote2Subjects);
            Assert.Equal(release1Subject2.Id, footnote2Subjects[0].SubjectId);
        }
    }

    [Fact]
    public async Task GetFootnotes_InvalidLinks_ReturnsFootnotesWithoutFloatingLinksAndLogsError()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var removedSubject = _fixture.DefaultSubject().Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetOrder(0).SetContent("Valid").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetOrder(1).SetContent("Partly floating").SetSubjects(ListOf(subject2, removedSubject)))
            .ForIndex(2, s => s.SetOrder(2).SetContent("Only floating").SetSubjects(ListOf(removedSubject)))
            .ForIndex(3, s => s.SetOrder(3).SetContent("No links").SetSubjects([]))
            .GenerateList(4);

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Subject.Add(removedSubject);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        var logger = new Mock<ILogger<FootnoteRepository>>(MockBehavior.Strict);
        logger.Setup(x =>
            x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>(
                    (v, _) =>
                        v.ToString()!.Contains(releaseVersion.Id.ToString())
                        && !v.ToString()!.Contains(footnotes[0].Id.ToString())
                        && v.ToString()!.Contains(footnotes[1].Id.ToString())
                        && v.ToString()!.Contains(footnotes[2].Id.ToString())
                        && v.ToString()!.Contains(footnotes[3].Id.ToString())
                ),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()
            )
        );

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context, logger.Object);
            var results = await repository.GetFootnotes(releaseVersion.Id);

            logger.VerifyAll();

            Assert.Equal(4, results.Count);

            Assert.Equal("Valid", results[0].Content);
            Assert.Equal(subject1.Id, Assert.Single(results[0].Subjects).SubjectId);

            Assert.Equal("Partly floating", results[1].Content);
            Assert.Equal(subject2.Id, Assert.Single(results[1].Subjects).SubjectId);

            Assert.Equal("Only floating", results[2].Content);
            Assert.Empty(results[2].Subjects);
            Assert.Empty(results[2].Filters);
            Assert.Empty(results[2].FilterGroups);
            Assert.Empty(results[2].FilterItems);
            Assert.Empty(results[2].Indicators);

            Assert.Equal("No links", results[3].Content);
        }
    }

    [Fact]
    public async Task GetFootnotes_FloatingFilterAndIndicatorLinks_ReturnsFootnotesWithoutFloatingLinksAndLogsError()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject().Generate())
            .Generate();

        var removedSubject = _fixture
            .DefaultSubject()
            .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
            .Generate();

        var removedSubjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(removedSubject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .ForIndex(0, s => s.SetOrder(0).SetFilters(ListOf(removedSubject.Filters[0])))
            .ForIndex(1, s => s.SetOrder(1).SetFilterGroups(ListOf(removedSubject.Filters[1].FilterGroups[0])))
            .ForIndex(2, s =>
                s.SetOrder(2).SetFilterItems(ListOf(removedSubject.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(3, s => s.SetOrder(3).SetIndicators(ListOf(removedSubjectIndicatorGroup.Indicators[0])))
            .GenerateList(4);

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.Add(releaseSubject);
            context.Subject.Add(removedSubject);
            context.IndicatorGroup.Add(removedSubjectIndicatorGroup);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        var logger = new Mock<ILogger<FootnoteRepository>>(MockBehavior.Strict);
        logger.Setup(x =>
            x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>(
                    (v, _) => footnotes.All(footnote => v.ToString()!.Contains(footnote.Id.ToString()))
                ),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()
            )
        );

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context, logger.Object);
            var results = await repository.GetFootnotes(releaseVersion.Id);

            logger.VerifyAll();

            Assert.Equal(footnotes.Select(footnote => footnote.Id), results.Select(footnote => footnote.Id));
            Assert.All(results, footnote =>
            {
                Assert.Equal(releaseSubject.SubjectId, Assert.Single(footnote.Subjects).SubjectId);
                Assert.Empty(footnote.Filters);
                Assert.Empty(footnote.FilterGroups);
                Assert.Empty(footnote.FilterItems);
                Assert.Empty(footnote.Indicators);
            });
        }
    }

    [Fact]
    public async Task GetFootnotes_NoFloatingLinks_DoesNotLogError()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject().Generate())
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.Add(releaseSubject);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(
                context,
                new Mock<ILogger<FootnoteRepository>>(MockBehavior.Strict).Object
            );
            var results = await repository.GetFootnotes(releaseVersion.Id);

            Assert.Equal(footnote.Id, Assert.Single(results).Id);
        }
    }

    [Fact]
    public async Task GetFootnote_FloatingLinks_ReturnsFootnoteWithoutFloatingLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject().Generate())
            .Generate();

        var removedSubject = _fixture
            .DefaultSubject()
            .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(1))
            .Generate();

        var removedSubjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(removedSubject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject, removedSubject))
            .WithFilters(removedSubject.Filters)
            .WithFilterGroups(removedSubject.Filters[0].FilterGroups)
            .WithFilterItems(removedSubject.Filters[0].FilterGroups[0].FilterItems)
            .WithIndicators(removedSubjectIndicatorGroup.Indicators)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.Add(releaseSubject);
            context.Subject.Add(removedSubject);
            context.IndicatorGroup.Add(removedSubjectIndicatorGroup);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var result = await repository.GetFootnote(releaseVersion.Id, footnote.Id);

            Assert.NotNull(result);
            Assert.Equal(footnote.Id, result.Id);
            Assert.Equal(releaseSubject.SubjectId, Assert.Single(result.Subjects).SubjectId);
            Assert.Empty(result.Filters);
            Assert.Empty(result.FilterGroups);
            Assert.Empty(result.FilterItems);
            Assert.Empty(result.Indicators);
        }
    }

    [Fact]
    public async Task GetFootnote_FootnoteBelongsToAnotherReleaseVersion_ReturnsNull()
    {
        var (releaseVersion, otherReleaseVersion) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(otherReleaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion, otherReleaseVersion);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var result = await repository.GetFootnote(releaseVersion.Id, footnote.Id);

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task GetFootnotes_FiltersBySubjectId()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetContent("Applied to subject 1").SetSubjects(ListOf(subject1)))
            .ForIndex(1, s => s.SetContent("Applied to subject 2").SetSubjects(ListOf(subject2)))
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.ReleaseVersion.AddRange(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetFootnotes(releaseVersion.Id, subject2.Id);

            Assert.Single(results);
            Assert.Equal("Applied to subject 2", results[0].Content);
        }
    }

    [Fact]
    public async Task GetFootnotes_FiltersCriteriaBySubjectId()
    {
        var releaseVersions = _fixture.DefaultStatsReleaseVersion().GenerateList(2);

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersions[0])
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).GenerateList(3))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
                    .Generate(2)
            )
            .GenerateList();

        var (subject1, subject2) = GetSubjectsTuple2(releaseSubjects);

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersions[0])
            .WithContent("Applies to all types of element")
            .WithSubjects(ListOf(subject1, subject2))
            .WithFilters(ListOf(subject1.Filters[0], subject2.Filters[0]))
            .WithFilterGroups(ListOf(subject1.Filters[1].FilterGroups[0], subject2.Filters[1].FilterGroups[0]))
            .WithFilterItems(
                ListOf(
                    subject1.Filters[2].FilterGroups[0].FilterItems[0],
                    subject2.Filters[2].FilterGroups[0].FilterItems[0]
                )
            )
            .WithIndicators(
                ListOf(subject1.IndicatorGroups[0].Indicators[0], subject2.IndicatorGroups[0].Indicators[0])
            )
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.Subject.AddRange(subject1, subject2);
            context.Filter.AddRange(subject1.Filters.Concat(subject2.Filters));
            context.IndicatorGroup.AddRange(subject1.IndicatorGroups[0], subject2.IndicatorGroups[0]);
            context.ReleaseVersion.AddRange(releaseVersions);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetFootnotes(releaseVersions[0].Id, subject1.Id);

            Assert.Single(results);
            Assert.Equal("Applies to all types of element", results[0].Content);

            Assert.Equal(releaseVersions[0].Id, results[0].ReleaseVersionId);

            var footnoteSubjects = results[0].Subjects.ToList();

            Assert.Single(footnoteSubjects);
            Assert.Equal(subject1.Id, footnoteSubjects[0].SubjectId);

            var footnoteFilters = results[0].Filters.ToList();

            Assert.Single(footnoteFilters);
            Assert.Equal(subject1.Id, footnoteFilters[0].SubjectId);

            var footnoteFilterGroups = results[0].FilterGroups.ToList();

            Assert.Single(footnoteFilterGroups);
            Assert.Equal(subject1.Id, footnoteFilterGroups[0].SubjectId);

            var footnoteFilterItems = results[0].FilterItems.ToList();

            Assert.Single(footnoteFilterItems);
            Assert.Equal(subject1.Id, footnoteFilterItems[0].SubjectId);

            var footnoteIndicators = results[0].Indicators.ToList();

            Assert.Single(footnoteIndicators);
            Assert.Equal(subject1.Id, footnoteIndicators[0].SubjectId);
        }
    }

    [Fact]
    public async Task GetFootnotes_OrdersFootnotes()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s =>
                s.SetContent("Footnote 3").Set(f => f.Order, 2).SetSubjects(ListOf(releaseSubject.Subject))
            )
            .ForIndex(1, s =>
                s.SetContent("Footnote 1").Set(f => f.Order, 0).SetSubjects(ListOf(releaseSubject.Subject))
            )
            .ForIndex(2, s =>
                s.SetContent("Footnote 2").Set(f => f.Order, 1).SetSubjects(ListOf(releaseSubject.Subject))
            )
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubject);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetFootnotes(releaseVersion.Id);

            Assert.Equal(3, results.Count);

            Assert.Equal("Footnote 1", results[0].Content);
            Assert.Equal(0, results[0].Order);

            Assert.Equal("Footnote 2", results[1].Content);
            Assert.Equal(1, results[1].Order);

            Assert.Equal("Footnote 3", results[2].Content);
            Assert.Equal(2, results[2].Order);
        }
    }

    [Fact]
    public async Task GetSubjectsWithNoFootnotes_FootnotePerSubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .ForIndex(4, s =>
                        s.SetIndicatorGroups(
                            _fixture
                                .DefaultIndicatorGroup()
                                .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                                .GenerateList(1)
                        )
                    )
                    .GenerateList(6)
            )
            .GenerateList();

        var subjectWithNoFootnotes = releaseSubjects[5].Subject;

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .ForIndex(0, s => s.SetSubjects(ListOf(releaseSubjects[0].Subject)))
            .ForIndex(1, s => s.SetFilters(ListOf(releaseSubjects[1].Subject.Filters[0])))
            .ForIndex(2, s => s.SetFilterGroups(ListOf(releaseSubjects[2].Subject.Filters[1].FilterGroups[0])))
            .ForIndex(3, s =>
                s.SetFilterItems(ListOf(releaseSubjects[3].Subject.Filters[2].FilterGroups[0].FilterItems[0]))
            )
            .ForIndex(4, s => s.SetIndicators(ListOf(releaseSubjects[4].Subject.IndicatorGroups[0].Indicators[0])))
            .GenerateList();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.AddRange(footnotes);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetSubjectsWithNoFootnotes(releaseVersion.Id);

            Assert.Single(results);
            Assert.Equal(subjectWithNoFootnotes.Id, results[0].Id);
        }
    }

    [Fact]
    public async Task GetSubjectsWithNoFootnotes_FootnoteForMultipleSubjects()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .Generate(2)
            )
            .GenerateList();

        var (subjectWithFootnotes, subjectWithNoFootnotes) = GetSubjectsTuple2(releaseSubjects);

        var subjectWithFootnotesIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(subjectWithFootnotes)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(subjectWithFootnotes))
            .WithFilters(ListOf(subjectWithFootnotes.Filters[0]))
            .WithFilterGroups(ListOf(subjectWithFootnotes.Filters[1].FilterGroups[0]))
            .WithFilterItems(ListOf(subjectWithFootnotes.Filters[2].FilterGroups[0].FilterItems[0]))
            .WithIndicators(ListOf(subjectWithFootnotesIndicatorGroup.Indicators[0]))
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            var results = await repository.GetSubjectsWithNoFootnotes(releaseVersion.Id);

            Assert.Single(results);

            Assert.Equal(subjectWithNoFootnotes.Id, results[0].Id);
        }
    }

    [Fact]
    public async Task DeleteFootnotesBySubject_FootnoteAlsoLinkedToSubjectOfAnotherReleaseVersion_DeletesFootnote()
    {
        var (releaseVersion1, releaseVersion2) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .ForIndex(0, s => s.SetReleaseVersion(releaseVersion1))
            .ForIndex(1, s => s.SetReleaseVersion(releaseVersion2))
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateList();

        var (subject, otherReleaseVersionSubject) = GetSubjectsTuple2(releaseSubjects);

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion1)
            .WithSubjects(ListOf(subject, otherReleaseVersionSubject))
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion1, releaseVersion2);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            await repository.DeleteFootnotesBySubject(releaseVersionId: releaseVersion1.Id, subjectId: subject.Id);
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(context.Footnote);
            Assert.Empty(context.SubjectFootnote);
        }
    }

    [Fact]
    public async Task DeleteFootnotesBySubject_FootnoteAlsoLinkedToAnotherSubjectOfSameReleaseVersion_DeletesOnlySubjectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(_fixture.DefaultSubject().Generate(2))
            .GenerateList();

        var (subject, otherSubject) = GetSubjectsTuple2(releaseSubjects);

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(subject, otherSubject))
            .WithOrder(1)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            await repository.DeleteFootnotesBySubject(releaseVersionId: releaseVersion.Id, subjectId: subject.Id);
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var remainingFootnote = Assert.Single(context.Footnote);
            Assert.Equal(footnote.Id, remainingFootnote.Id);
            Assert.Equal(1, remainingFootnote.Order);

            var subjectFootnote = Assert.Single(context.SubjectFootnote);
            Assert.Equal(footnote.Id, subjectFootnote.FootnoteId);
            Assert.Equal(otherSubject.Id, subjectFootnote.SubjectId);
        }
    }

    [Fact]
    public async Task DeleteFootnotesBySubject_FootnoteAlsoLinkedToFiltersAndIndicatorsOfAnotherSubjectOfSameReleaseVersion_DeletesOnlySubjectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .Generate(2)
            )
            .GenerateList();

        var (subject, otherSubject) = GetSubjectsTuple2(releaseSubjects);

        var subjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(subject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var otherSubjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(otherSubject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var otherSubjectFilter = otherSubject.Filters[0];
        var otherSubjectFilterGroup = otherSubject.Filters[1].FilterGroups[0];
        var otherSubjectFilterItem = otherSubject.Filters[2].FilterGroups[0].FilterItems[0];
        var otherSubjectIndicator = otherSubjectIndicatorGroup.Indicators[0];

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithFilters(ListOf(subject.Filters[0], otherSubjectFilter))
            .WithFilterGroups(ListOf(subject.Filters[1].FilterGroups[0], otherSubjectFilterGroup))
            .WithFilterItems(ListOf(subject.Filters[2].FilterGroups[0].FilterItems[0], otherSubjectFilterItem))
            .WithIndicators(ListOf(subjectIndicatorGroup.Indicators[0], otherSubjectIndicator))
            .WithOrder(1)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.Add(releaseVersion);
            context.ReleaseSubject.AddRange(releaseSubjects);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            await repository.DeleteFootnotesBySubject(releaseVersionId: releaseVersion.Id, subjectId: subject.Id);
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var remainingFootnote = Assert.Single(context.Footnote);
            Assert.Equal(footnote.Id, remainingFootnote.Id);
            Assert.Equal(1, remainingFootnote.Order);

            Assert.Empty(context.SubjectFootnote);

            var filterFootnote = Assert.Single(context.FilterFootnote);
            Assert.Equal(footnote.Id, filterFootnote.FootnoteId);
            Assert.Equal(otherSubjectFilter.Id, filterFootnote.FilterId);
            Assert.Equal(otherSubject.Id, filterFootnote.SubjectId);

            var filterGroupFootnote = Assert.Single(context.FilterGroupFootnote);
            Assert.Equal(footnote.Id, filterGroupFootnote.FootnoteId);
            Assert.Equal(otherSubjectFilterGroup.Id, filterGroupFootnote.FilterGroupId);
            Assert.Equal(otherSubject.Id, filterGroupFootnote.SubjectId);

            var filterItemFootnote = Assert.Single(context.FilterItemFootnote);
            Assert.Equal(footnote.Id, filterItemFootnote.FootnoteId);
            Assert.Equal(otherSubjectFilterItem.Id, filterItemFootnote.FilterItemId);
            Assert.Equal(otherSubject.Id, filterItemFootnote.SubjectId);

            var indicatorFootnote = Assert.Single(context.IndicatorFootnote);
            Assert.Equal(footnote.Id, indicatorFootnote.FootnoteId);
            Assert.Equal(otherSubjectIndicator.Id, indicatorFootnote.IndicatorId);
            Assert.Equal(otherSubject.Id, indicatorFootnote.SubjectId);
        }
    }

    [Fact]
    public async Task CopyFootnotes_OnlyCopiesLinksToSubjectsOfTargetReleaseVersion()
    {
        var (sourceReleaseVersion, targetReleaseVersion) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var sourceReleaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(sourceReleaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .Generate(2)
            )
            .GenerateList();

        var (copiedSubject, excludedSubject) = GetSubjectsTuple2(sourceReleaseSubjects);

        var targetReleaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(targetReleaseVersion)
            .WithSubject(copiedSubject)
            .Generate();

        var copiedSubjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(copiedSubject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var excludedSubjectIndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithSubject(excludedSubject)
            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
            .Generate();

        var copiedSubjectFilter = copiedSubject.Filters[0];
        var copiedSubjectFilterGroup = copiedSubject.Filters[1].FilterGroups[0];
        var copiedSubjectFilterItem = copiedSubject.Filters[2].FilterGroups[0].FilterItems[0];
        var copiedSubjectIndicator = copiedSubjectIndicatorGroup.Indicators[0];

        var footnoteWithFiltersAndIndicators = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(sourceReleaseVersion)
            .WithFilters(ListOf(copiedSubjectFilter, excludedSubject.Filters[0]))
            .WithFilterGroups(ListOf(copiedSubjectFilterGroup, excludedSubject.Filters[1].FilterGroups[0]))
            .WithFilterItems(ListOf(copiedSubjectFilterItem, excludedSubject.Filters[2].FilterGroups[0].FilterItems[0]))
            .WithIndicators(ListOf(copiedSubjectIndicator, excludedSubjectIndicatorGroup.Indicators[0]))
            .WithOrder(0)
            .Generate();

        var footnoteWithSubjects = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(sourceReleaseVersion)
            .WithSubjects(ListOf(copiedSubject, excludedSubject))
            .WithOrder(1)
            .Generate();

        var footnoteOnlyForExcludedSubject = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(sourceReleaseVersion)
            .WithSubjects(ListOf(excludedSubject))
            .WithOrder(2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(sourceReleaseVersion, targetReleaseVersion);
            context.ReleaseSubject.AddRange(sourceReleaseSubjects);
            context.ReleaseSubject.Add(targetReleaseSubject);
            context.Footnote.AddRange(
                footnoteWithFiltersAndIndicators,
                footnoteWithSubjects,
                footnoteOnlyForExcludedSubject
            );
            await context.SaveChangesAsync();
        }

        Dictionary<Guid, Guid> copiedFootnoteIdsBySourceId;

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            copiedFootnoteIdsBySourceId = await repository.CopyFootnotes(
                sourceReleaseVersionId: sourceReleaseVersion.Id,
                targetReleaseVersionId: targetReleaseVersion.Id
            );
        }

        Assert.Equal(
            SetOf(footnoteWithFiltersAndIndicators.Id, footnoteWithSubjects.Id),
            copiedFootnoteIdsBySourceId.Keys.ToHashSet()
        );

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var targetFootnotes = await context
                .Footnote.Include(footnote => footnote.Filters)
                .Include(footnote => footnote.FilterGroups)
                .Include(footnote => footnote.FilterItems)
                .Include(footnote => footnote.Indicators)
                .Include(footnote => footnote.Subjects)
                .Where(footnote => footnote.ReleaseVersionId == targetReleaseVersion.Id)
                .ToDictionaryAsync(footnote => footnote.Id);

            Assert.Equal(2, targetFootnotes.Count);

            var copiedFootnoteWithFiltersAndIndicators = targetFootnotes[
                copiedFootnoteIdsBySourceId[footnoteWithFiltersAndIndicators.Id]
            ];
            Assert.Equal(
                copiedSubjectFilter.Id,
                Assert.Single(copiedFootnoteWithFiltersAndIndicators.Filters).FilterId
            );
            Assert.Equal(
                copiedSubjectFilterGroup.Id,
                Assert.Single(copiedFootnoteWithFiltersAndIndicators.FilterGroups).FilterGroupId
            );
            Assert.Equal(
                copiedSubjectFilterItem.Id,
                Assert.Single(copiedFootnoteWithFiltersAndIndicators.FilterItems).FilterItemId
            );
            Assert.Equal(
                copiedSubjectIndicator.Id,
                Assert.Single(copiedFootnoteWithFiltersAndIndicators.Indicators).IndicatorId
            );
            Assert.Empty(copiedFootnoteWithFiltersAndIndicators.Subjects);

            var copiedFootnoteWithSubjects = targetFootnotes[copiedFootnoteIdsBySourceId[footnoteWithSubjects.Id]];
            Assert.Equal(copiedSubject.Id, Assert.Single(copiedFootnoteWithSubjects.Subjects).SubjectId);
            Assert.Empty(copiedFootnoteWithSubjects.Filters);
            Assert.Empty(copiedFootnoteWithSubjects.FilterGroups);
            Assert.Empty(copiedFootnoteWithSubjects.FilterItems);
            Assert.Empty(copiedFootnoteWithSubjects.Indicators);
        }
    }

    [Fact]
    public async Task DeleteFootnote_FootnoteBelongsToAnotherReleaseVersion_Throws()
    {
        var (releaseVersion1, releaseVersion2) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion2).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            context.ReleaseVersion.AddRange(releaseVersion1, releaseVersion2);
            context.Footnote.Add(footnote);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var repository = BuildFootnoteRepository(context);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.DeleteFootnote(releaseVersionId: releaseVersion1.Id, footnoteId: footnote.Id)
            );
        }

        await using (var context = InMemoryStatisticsDbContext(contextId))
        {
            var remainingFootnote = Assert.Single(context.Footnote);
            Assert.Equal(footnote.Id, remainingFootnote.Id);
            Assert.Equal(releaseVersion2.Id, remainingFootnote.ReleaseVersionId);
        }
    }

    private static Tuple<Subject, Subject> GetSubjectsTuple2(List<ReleaseSubject> releaseSubjects)
    {
        return releaseSubjects.Select(rs => rs.Subject).ToTuple2();
    }

    private static Tuple<Subject, Subject, Subject> GetSubjectsTuple3(List<ReleaseSubject> releaseSubjects)
    {
        return releaseSubjects.Select(rs => rs.Subject).ToTuple3();
    }

    private static async Task<List<Footnote>> GetFootnotesForFilterItemsAndIndicators(
        StatisticsDbContext context,
        Guid releaseVersionId,
        Guid subjectId,
        List<Guid> filterItemIds,
        List<Guid> indicatorIds
    )
    {
        var filterItems = await context
            .FilterItem.Include(fi => fi.FilterGroup)
            .Where(fi => filterItemIds.Contains(fi.Id))
            .ToListAsync();

        return await BuildFootnoteRepository(context)
            .GetFootnotesForSelection(
                releaseVersionId: releaseVersionId,
                subjectId: subjectId,
                filterItems: filterItems,
                indicatorIds: indicatorIds
            );
    }

    private static FootnoteRepository BuildFootnoteRepository(
        StatisticsDbContext context,
        ILogger<FootnoteRepository>? logger = null
    )
    {
        return new FootnoteRepository(context, logger ?? Mock.Of<ILogger<FootnoteRepository>>());
    }
}
