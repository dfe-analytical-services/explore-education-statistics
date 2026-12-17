#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels.Statistics;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces.Security;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Data.Storage.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests.Utils.StorageDataSetTestUtils;
using static Moq.MockBehavior;
using DataStorageVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.DataStorageVersion;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;
using RolloverReviewItem = GovUk.Education.ExploreEducationStatistics.Content.Model.RolloverReviewItem;
using RolloverReviewItemType = GovUk.Education.ExploreEducationStatistics.Content.Model.RolloverReviewItemType;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class FootnoteServiceTests
{
    private readonly DataFixture _fixture = new();

    [Fact]
    public async Task CreateFootnote_SubjectNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(contextId, releaseVersion);

        var unlinkedSubjectId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            subjectIds: SetOf(unlinkedSubjectId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [unlinkedSubjectId]),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_SubjectIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId, subjectIds: SetOf(subject.Id));

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = [],
                    Selected = true,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_FilterNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var unlinkedFilterId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(unlinkedFilterId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [unlinkedFilterId],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_FilterIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId, filterIds: SetOf(filter.Id));

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new() { FilterGroups = [], Selected = true },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_FilterGroupNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var unlinkedFilterGroupId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterGroupIds: SetOf(unlinkedFilterGroupId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [unlinkedFilterGroupId],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_FilterGroupIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterGroupIds: SetOf(filterGroup.Id)
        );

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [], Selected = true },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_FilterItemNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var unlinkedFilterItemId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterItemIds: SetOf(unlinkedFilterItemId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [unlinkedFilterItemId],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_FilterItemIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterItemIds: SetOf(filterItem.Id)
        );

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [filterItem.Id.ToString()], Selected = false },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_IndicatorNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var unlinkedIndicatorId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            indicatorIds: SetOf(unlinkedIndicatorId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: [unlinkedIndicatorId]
            ),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_IndicatorIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject = _fixture
            .DefaultSubject()
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            indicatorIds: SetOf(indicator.Id)
        );

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = new() { [indicatorGroup.Id] = new() { Indicators = [indicator.Id.ToString()] } },
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_WithFiltersAndIndicatorsAndSubjectsWhichAreAllLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var subject2 = _fixture.DefaultSubject().Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2)
        );

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            content: "Test footnote",
            filterIds: SetOf(filter.Id),
            filterGroupIds: SetOf(filterGroup.Id),
            filterItemIds: SetOf(filterItem.Id),
            indicatorIds: SetOf(indicator.Id),
            subjectIds: SetOf(subject2.Id)
        );

        var footnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject1.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [filterItem.Id.ToString()], Selected = true },
                            },
                            Selected = true,
                        },
                    },
                    IndicatorGroups = new() { [indicatorGroup.Id] = new() { Indicators = [indicator.Id.ToString()] } },
                    Selected = false,
                },
                [subject2.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = [],
                    Selected = true,
                },
            },
            footnote.Subjects
        );
        Assert.Equal("Test footnote", footnote.Content);
    }

    [Theory]
    [InlineData(true, false, false, false, false)]
    [InlineData(false, true, false, false, false)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, false, true, false)]
    [InlineData(false, false, false, false, true)]
    public async Task CreateFootnote_WithFiltersAndIndicatorsAndSubjectsWhichAreAllLinkedToReleaseExceptOne_ReturnsValidationResult(
        bool filterMissing,
        bool filterGroupMissing,
        bool filterItemMissing,
        bool indicatorMissing,
        bool subjectMissing
    )
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var subject2 = _fixture.DefaultSubject().Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2)
        );

        var unlinkedId = Guid.NewGuid();

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(filterMissing ? unlinkedId : filter.Id),
            filterGroupIds: SetOf(filterGroupMissing ? unlinkedId : filterGroup.Id),
            filterItemIds: SetOf(filterItemMissing ? unlinkedId : filterItem.Id),
            indicatorIds: SetOf(indicatorMissing ? unlinkedId : indicator.Id),
            subjectIds: SetOf(subjectMissing ? unlinkedId : subject2.Id)
        );

        if (subjectMissing)
        {
            result.AssertBadRequestWithErrorViewModels([
                ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [unlinkedId]),
            ]);
        }
        else
        {
            result.AssertBadRequestWithErrorViewModels([
                ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                    releaseVersion.Id,
                    unlinkedFilterIds: filterMissing ? [unlinkedId] : [],
                    unlinkedFilterGroupIds: filterGroupMissing ? [unlinkedId] : [],
                    unlinkedFilterItemIds: filterItemMissing ? [unlinkedId] : [],
                    unlinkedIndicatorIds: indicatorMissing ? [unlinkedId] : []
                ),
            ]);
        }
    }

    [Fact]
    public async Task CreateFootnote_AllIdsLinkedToFirstSubject_DoesNotReadRemainingSubjects()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var subject2 = _fixture.DefaultSubject().Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2)
        );

        var dataSet = new Mock<IStorageDataSet>(Strict);
        dataSet
            .Setup(ds => ds.ListFilters(includeItems: true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListOf(filter));
        dataSet.Setup(ds => ds.ListIndicatorGroups(It.IsAny<CancellationToken>())).ReturnsAsync(ListOf(indicatorGroup));

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(Strict);
        storageDataSetResolver
            .Setup(r => r.Resolve(subject1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet.Object);

        // NOTE: subject2 shouldn't be resolved

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(filter.Id),
            filterGroupIds: SetOf(filterGroup.Id),
            filterItemIds: SetOf(filterItem.Id),
            indicatorIds: SetOf(indicator.Id),
            storageDataSetResolver: storageDataSetResolver.Object
        );

        VerifyAllMocks(dataSet, storageDataSetResolver);

        result.AssertRight();
    }

    [Fact]
    public async Task CreateFootnote_IdsLinkedToDifferentSubjects_CreatesLinksWithEachIdsSubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var subject1FilterItem = _fixture.DefaultFilterItem().Generate();
        var subject1FilterGroup = _fixture
            .DefaultFilterGroup()
            .WithFilterItems(new List<FilterItem> { subject1FilterItem })
            .Generate();
        var subject1Filter = _fixture
            .DefaultFilter()
            .WithFilterGroups(new List<FilterGroup> { subject1FilterGroup })
            .Generate();
        var subject1Indicator = _fixture.DefaultIndicator().Generate();
        var subject1IndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { subject1Indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { subject1Filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { subject1IndicatorGroup })
            .Generate();
        var subject2FilterItem = _fixture.DefaultFilterItem().Generate();
        var subject2FilterGroup = _fixture
            .DefaultFilterGroup()
            .WithFilterItems(new List<FilterItem> { subject2FilterItem })
            .Generate();
        var subject2Filter = _fixture
            .DefaultFilter()
            .WithFilterGroups(new List<FilterGroup> { subject2FilterGroup })
            .Generate();
        var subject2Indicator = _fixture.DefaultIndicator().Generate();
        var subject2IndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { subject2Indicator })
            .Generate();
        var subject2 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { subject2Filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { subject2IndicatorGroup })
            .Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2)
        );

        // Each subject has ids still to link whichever subject is read first
        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(subject1Filter.Id),
            filterGroupIds: SetOf(subject2FilterGroup.Id),
            filterItemIds: SetOf(subject1FilterItem.Id, subject2FilterItem.Id),
            indicatorIds: SetOf(subject2Indicator.Id)
        );

        var footnote = result.AssertRight();

        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject1.Id] = new()
                {
                    Filters = new()
                    {
                        [subject1Filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [subject1FilterGroup.Id] = new()
                                {
                                    FilterItems = [subject1FilterItem.Id.ToString()],
                                    Selected = false,
                                },
                            },
                            Selected = true,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
                [subject2.Id] = new()
                {
                    Filters = new()
                    {
                        [subject2Filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [subject2FilterGroup.Id] = new()
                                {
                                    FilterItems = [subject2FilterItem.Id.ToString()],
                                    Selected = true,
                                },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = new()
                    {
                        [subject2IndicatorGroup.Id] = new() { Indicators = [subject2Indicator.Id.ToString()] },
                    },
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_OnlyFilterIdsUnlinkedAfterFirstSubject_ReadsRemainingSubjectsFiltersWithoutItems()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var subject1FilterItem = _fixture.DefaultFilterItem().Generate();
        var subject1FilterGroup = _fixture
            .DefaultFilterGroup()
            .WithFilterItems(new List<FilterItem> { subject1FilterItem })
            .Generate();
        var subject1Filter = _fixture
            .DefaultFilter()
            .WithFilterGroups(new List<FilterGroup> { subject1FilterGroup })
            .Generate();
        var subject1 = _fixture.DefaultSubject().WithFilters(new List<Filter> { subject1Filter }).Generate();
        var subject2Filter = _fixture.DefaultFilter().Generate();
        var subject2 = _fixture.DefaultSubject().WithFilters(new List<Filter> { subject2Filter }).Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2)
        );

        var subject1DataSet = new Mock<IStorageDataSet>(Strict);
        subject1DataSet
            .Setup(ds => ds.ListFilters(includeItems: true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListOf(subject1Filter));

        // Only a filter id is left to link once subject1's filter item is linked
        var subject2DataSet = new Mock<IStorageDataSet>(Strict);
        subject2DataSet
            .Setup(ds => ds.ListFilters(includeItems: false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListOf(subject2Filter));

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(Strict);
        storageDataSetResolver
            .Setup(r => r.Resolve(subject1.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subject1DataSet.Object);
        storageDataSetResolver
            .Setup(r => r.Resolve(subject2.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subject2DataSet.Object);

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(subject2Filter.Id),
            filterItemIds: SetOf(subject1FilterItem.Id),
            storageDataSetResolver: storageDataSetResolver.Object
        );

        VerifyAllMocks(subject1DataSet, subject2DataSet, storageDataSetResolver);

        var footnote = result.AssertRight();

        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject1.Id] = new()
                {
                    Filters = new()
                    {
                        [subject1Filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [subject1FilterGroup.Id] = new()
                                {
                                    FilterItems = [subject1FilterItem.Id.ToString()],
                                    Selected = false,
                                },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
                [subject2.Id] = new()
                {
                    Filters = new()
                    {
                        [subject2Filter.Id] = new() { FilterGroups = [], Selected = true },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            footnote.Subjects
        );
    }

    [Fact]
    public async Task CreateFootnote_OnlyFilterIdsSpecified_ReadsFiltersWithoutItems()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject)
        );

        var dataSet = new Mock<IStorageDataSet>(Strict);
        dataSet
            .Setup(ds => ds.ListFilters(includeItems: false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListOf(filter));

        var storageDataSetResolver = new Mock<IStorageDataSetResolver>(Strict);
        storageDataSetResolver
            .Setup(r => r.Resolve(subject.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataSet.Object);

        var result = await CreateFootnoteWithConfiguration(
            releaseVersion.Id,
            contextId,
            filterIds: SetOf(filter.Id),
            storageDataSetResolver: storageDataSetResolver.Object
        );

        VerifyAllMocks(dataSet, storageDataSetResolver);

        result.AssertRight();
    }

    [Fact]
    public async Task UpdateFootnote_SubjectNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(contextId, releaseVersion, footnotes: ListOf(footnote));

        var unlinkedSubjectId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            subjectIds: SetOf(unlinkedSubjectId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [unlinkedSubjectId]),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_SubjectIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            subjectIds: SetOf(subject.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = [],
                    Selected = true,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_FilterNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var unlinkedFilterId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterIds: SetOf(unlinkedFilterId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [unlinkedFilterId],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_FilterIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterIds: SetOf(filter.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new() { FilterGroups = [], Selected = true },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_FilterGroupNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var unlinkedFilterGroupId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterGroupIds: SetOf(unlinkedFilterGroupId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [unlinkedFilterGroupId],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_FilterGroupIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filterGroup = _fixture.DefaultFilterGroup().Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterGroupIds: SetOf(filterGroup.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [], Selected = true },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_FilterItemNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filterGroup = _fixture.DefaultFilterGroup().Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var unlinkedFilterItemId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterItemIds: SetOf(unlinkedFilterItemId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [unlinkedFilterItemId],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_FilterItemIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var subject = _fixture.DefaultSubject().WithFilters(new List<Filter> { filter }).Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterItemIds: SetOf(filterItem.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [filterItem.Id.ToString()], Selected = false },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_IndicatorNotLinkedToRelease_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var subject = _fixture.DefaultSubject().Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var unlinkedIndicatorId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            indicatorIds: SetOf(unlinkedIndicatorId)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: [unlinkedIndicatorId]
            ),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_IndicatorIsLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject = _fixture
            .DefaultSubject()
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject),
            releaseSubjects: ListOf(releaseSubject),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            indicatorIds: SetOf(indicator.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = new() { [indicatorGroup.Id] = new() { Indicators = [indicator.Id.ToString()] } },
                    Selected = false,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_WithFiltersAndIndicatorsAndSubjectsWhichAreAllLinkedToRelease_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var subject2 = _fixture.DefaultSubject().Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2),
            footnotes: ListOf(footnote)
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterIds: SetOf(filter.Id),
            filterGroupIds: SetOf(filterGroup.Id),
            filterItemIds: SetOf(filterItem.Id),
            indicatorIds: SetOf(indicator.Id),
            subjectIds: SetOf(subject2.Id)
        );

        var updatedFootnote = result.AssertRight();
        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject1.Id] = new()
                {
                    Filters = new()
                    {
                        [filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [filterGroup.Id] = new() { FilterItems = [filterItem.Id.ToString()], Selected = true },
                            },
                            Selected = true,
                        },
                    },
                    IndicatorGroups = new() { [indicatorGroup.Id] = new() { Indicators = [indicator.Id.ToString()] } },
                    Selected = false,
                },
                [subject2.Id] = new()
                {
                    Filters = [],
                    IndicatorGroups = [],
                    Selected = true,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Fact]
    public async Task UpdateFootnote_IdsLinkedToDifferentSubjects_CreatesLinksWithEachIdsSubject()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var subject1FilterItem = _fixture.DefaultFilterItem().Generate();
        var subject1FilterGroup = _fixture
            .DefaultFilterGroup()
            .WithFilterItems(new List<FilterItem> { subject1FilterItem })
            .Generate();
        var subject1Filter = _fixture
            .DefaultFilter()
            .WithFilterGroups(new List<FilterGroup> { subject1FilterGroup })
            .Generate();
        var subject1Indicator = _fixture.DefaultIndicator().Generate();
        var subject1IndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { subject1Indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { subject1Filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { subject1IndicatorGroup })
            .Generate();
        var subject2FilterItem = _fixture.DefaultFilterItem().Generate();
        var subject2FilterGroup = _fixture
            .DefaultFilterGroup()
            .WithFilterItems(new List<FilterItem> { subject2FilterItem })
            .Generate();
        var subject2Filter = _fixture
            .DefaultFilter()
            .WithFilterGroups(new List<FilterGroup> { subject2FilterGroup })
            .Generate();
        var subject2Indicator = _fixture.DefaultIndicator().Generate();
        var subject2IndicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { subject2Indicator })
            .Generate();
        var subject2 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { subject2Filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { subject2IndicatorGroup })
            .Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2),
            footnotes: ListOf(footnote)
        );

        // Each subject has ids still to link whichever subject is read first
        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterIds: SetOf(subject1Filter.Id),
            filterGroupIds: SetOf(subject2FilterGroup.Id),
            filterItemIds: SetOf(subject1FilterItem.Id, subject2FilterItem.Id),
            indicatorIds: SetOf(subject2Indicator.Id)
        );

        var updatedFootnote = result.AssertRight();

        Assert.Equivalent(
            new Dictionary<Guid, FootnoteSubjectViewModel>
            {
                [subject1.Id] = new()
                {
                    Filters = new()
                    {
                        [subject1Filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [subject1FilterGroup.Id] = new()
                                {
                                    FilterItems = [subject1FilterItem.Id.ToString()],
                                    Selected = false,
                                },
                            },
                            Selected = true,
                        },
                    },
                    IndicatorGroups = [],
                    Selected = false,
                },
                [subject2.Id] = new()
                {
                    Filters = new()
                    {
                        [subject2Filter.Id] = new()
                        {
                            FilterGroups = new()
                            {
                                [subject2FilterGroup.Id] = new()
                                {
                                    FilterItems = [subject2FilterItem.Id.ToString()],
                                    Selected = true,
                                },
                            },
                            Selected = false,
                        },
                    },
                    IndicatorGroups = new()
                    {
                        [subject2IndicatorGroup.Id] = new() { Indicators = [subject2Indicator.Id.ToString()] },
                    },
                    Selected = false,
                },
            },
            updatedFootnote.Subjects
        );
    }

    [Theory]
    [InlineData(true, false, false, false, false)]
    [InlineData(false, true, false, false, false)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, false, true, false)]
    [InlineData(false, false, false, false, true)]
    public async Task UpdateFootnote_WithFiltersAndIndicatorsAndSubjectsWhichAreAllLinkedToReleaseExceptOne_ReturnsValidationResult(
        bool filterMissing,
        bool filterGroupMissing,
        bool filterItemMissing,
        bool indicatorMissing,
        bool subjectMissing
    )
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();
        var filterItem = _fixture.DefaultFilterItem().Generate();
        var filterGroup = _fixture.DefaultFilterGroup().WithFilterItems(new List<FilterItem> { filterItem }).Generate();
        var filter = _fixture.DefaultFilter().WithFilterGroups(new List<FilterGroup> { filterGroup }).Generate();
        var indicator = _fixture.DefaultIndicator().Generate();
        var indicatorGroup = _fixture
            .DefaultIndicatorGroup()
            .WithIndicators(new List<Indicator> { indicator })
            .Generate();
        var subject1 = _fixture
            .DefaultSubject()
            .WithFilters(new List<Filter> { filter })
            .WithIndicatorGroups(new List<IndicatorGroup> { indicatorGroup })
            .Generate();
        var subject2 = _fixture.DefaultSubject().Generate();
        var releaseSubject1 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject1)
            .Generate();
        var releaseSubject2 = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(subject2)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject1, subject2),
            releaseSubjects: ListOf(releaseSubject1, releaseSubject2),
            footnotes: ListOf(footnote)
        );

        var unlinkedId = Guid.NewGuid();

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            filterIds: SetOf(filterMissing ? unlinkedId : filter.Id),
            filterGroupIds: SetOf(filterGroupMissing ? unlinkedId : filterGroup.Id),
            filterItemIds: SetOf(filterItemMissing ? unlinkedId : filterItem.Id),
            indicatorIds: SetOf(indicatorMissing ? unlinkedId : indicator.Id),
            subjectIds: SetOf(subjectMissing ? unlinkedId : subject2.Id)
        );

        if (subjectMissing)
        {
            result.AssertBadRequestWithErrorViewModels([
                ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [unlinkedId]),
            ]);
        }
        else
        {
            result.AssertBadRequestWithErrorViewModels([
                ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                    releaseVersion.Id,
                    unlinkedFilterIds: filterMissing ? [unlinkedId] : [],
                    unlinkedFilterGroupIds: filterGroupMissing ? [unlinkedId] : [],
                    unlinkedFilterItemIds: filterItemMissing ? [unlinkedId] : [],
                    unlinkedIndicatorIds: indicatorMissing ? [unlinkedId] : []
                ),
            ]);
        }
    }

    [Fact]
    public async Task CreateFootnote_MultipleFootnotesHaveExpectedOrder()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        // Create a release which already has some existing footnotes
        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(2);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.Subject.Add(releaseSubject.Subject);
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.Add(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = (
                await service.CreateFootnote(
                    releaseVersionId: releaseVersion.Id,
                    "New Footnote",
                    filterIds: SetOf<Guid>(),
                    filterGroupIds: SetOf<Guid>(),
                    filterItemIds: SetOf<Guid>(),
                    indicatorIds: SetOf<Guid>(),
                    subjectIds: SetOf(releaseSubject.Subject.Id)
                )
            ).AssertRight();

            VerifyAllMocks(dataBlockService);

            Assert.Equal("New Footnote", result.Content);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            Assert.Equal(3, retrievedFootnotes.Count);

            Assert.Equal("Footnote 0 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
            Assert.Equal("New Footnote", retrievedFootnotes[2].Content);
            Assert.Equal(2, retrievedFootnotes[2].Order);
        }
    }

    [Fact]
    public async Task GetFootnote()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(1))
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
            )
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .WithFilters(releaseSubject.Subject.Filters)
            .WithFilterGroups(releaseSubject.Subject.Filters[0].FilterGroups)
            .WithFilterItems(releaseSubject.Subject.Filters[0].FilterGroups[0].FilterItems)
            .WithIndicators(releaseSubject.Subject.IndicatorGroups[0].Indicators)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.Add(releaseSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext: contentDbContext);

            var result = await service.GetFootnote(releaseVersion.Id, footnote.Id);
            var retrievedFootnote = result.AssertRight();

            Assert.Equal(footnote.Id, retrievedFootnote.Id);
            Assert.Equal("Footnote 0 :: Content", retrievedFootnote.Content);

            var subject = releaseSubject.Subject;
            var filter = subject.Filters[0];
            var filterGroup = filter.FilterGroups[0];
            var indicatorGroup = subject.IndicatorGroups[0];

            Assert.Equivalent(
                new Dictionary<Guid, FootnoteSubjectViewModel>
                {
                    [subject.Id] = new()
                    {
                        Filters = new()
                        {
                            [filter.Id] = new()
                            {
                                FilterGroups = new()
                                {
                                    [filterGroup.Id] = new()
                                    {
                                        FilterItems = [filterGroup.FilterItems[0].Id.ToString()],
                                        Selected = true,
                                    },
                                },
                                Selected = true,
                            },
                        },
                        IndicatorGroups = new()
                        {
                            [indicatorGroup.Id] = new() { Indicators = [indicatorGroup.Indicators[0].Id.ToString()] },
                        },
                        Selected = true,
                    },
                },
                retrievedFootnote.Subjects
            );
        }
    }

    [Fact]
    public async Task GetFootnote_BuildsLinkHierarchyFromLinkParentIds()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var contentReleaseVersion = _fixture
            .DefaultReleaseVersion()
            .WithId(releaseVersion.Id)
            .WithRelease(_fixture.DefaultRelease())
            .Generate();

        var subjectId = Guid.NewGuid();
        var filter1Id = Guid.NewGuid();
        var filter1Group1Id = Guid.NewGuid();
        var filter1Group1Item1Id = Guid.NewGuid();
        var filter1Group2Id = Guid.NewGuid();
        var filter2Id = Guid.NewGuid();
        var indicatorGroupId = Guid.NewGuid();
        var indicatorId = Guid.NewGuid();

        var footnote = new Footnote
        {
            Id = Guid.NewGuid(),
            ReleaseVersionId = releaseVersion.Id,
            Content = "Footnote",
            Filters = [new FilterFootnote { FilterId = filter2Id, SubjectId = subjectId }],
            FilterGroups =
            [
                new FilterGroupFootnote
                {
                    FilterGroupId = filter1Group2Id,
                    FilterId = filter1Id,
                    SubjectId = subjectId,
                },
            ],
            FilterItems =
            [
                new FilterItemFootnote
                {
                    FilterItemId = filter1Group1Item1Id,
                    FilterGroupId = filter1Group1Id,
                    FilterId = filter1Id,
                    SubjectId = subjectId,
                },
            ],
            Indicators =
            [
                new IndicatorFootnote
                {
                    IndicatorId = indicatorId,
                    IndicatorGroupId = indicatorGroupId,
                    SubjectId = subjectId,
                },
            ],
            Subjects = [],
        };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(contentReleaseVersion);
            await contentDbContext.SaveChangesAsync();
        }

        FootnoteViewModel viewModel;

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext: contentDbContext);

            var result = await service.GetFootnote(releaseVersion.Id, footnote.Id);
            viewModel = result.AssertRight();
        }

        var subject = Assert.Single(viewModel.Subjects);
        Assert.Equal(subjectId, subject.Key);
        Assert.False(subject.Value.Selected);

        Assert.Equal(2, subject.Value.Filters.Count);

        var filter1ViewModel = subject.Value.Filters[filter1Id];
        Assert.False(filter1ViewModel.Selected);
        Assert.Equal(2, filter1ViewModel.FilterGroups.Count);
        Assert.False(filter1ViewModel.FilterGroups[filter1Group1Id].Selected);
        Assert.Equal(
            ListOf(filter1Group1Item1Id.ToString()),
            filter1ViewModel.FilterGroups[filter1Group1Id].FilterItems
        );
        Assert.True(filter1ViewModel.FilterGroups[filter1Group2Id].Selected);
        Assert.Empty(filter1ViewModel.FilterGroups[filter1Group2Id].FilterItems);

        var filter2ViewModel = subject.Value.Filters[filter2Id];
        Assert.True(filter2ViewModel.Selected);
        Assert.Empty(filter2ViewModel.FilterGroups);

        var indicatorGroup = Assert.Single(subject.Value.IndicatorGroups);
        Assert.Equal(indicatorGroupId, indicatorGroup.Key);
        Assert.Equal(ListOf(indicatorId.ToString()), indicatorGroup.Value.Indicators);
    }

    [Fact]
    public async Task GetFootnote_ReleaseNotFound()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext: contentDbContext);

            var invalidReleaseVersionId = Guid.NewGuid();
            var result = await service.GetFootnote(releaseVersionId: invalidReleaseVersionId, footnoteId: footnote.Id);

            result.AssertNotFound();
        }
    }

    [Fact]
    public async Task GetFootnote_ReleaseAndFootnoteNotRelated()
    {
        var (releaseVersion, otherReleaseVersion) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion, otherReleaseVersion);
            statisticsDbContext.Footnote.Add(footnote);

            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.AddRange(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate(),
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(otherReleaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );

            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext: contentDbContext);

            var result = await service.GetFootnote(otherReleaseVersion.Id, footnote.Id);

            result.AssertNotFound();
        }
    }

    [Fact]
    public async Task GetFootnotes_IncludesRolloverStatus()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var contentReleaseVersion = _fixture
            .DefaultReleaseVersion()
            .WithId(releaseVersion.Id)
            .WithRelease(_fixture.DefaultRelease())
            .Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        var (rolledOverFootnote, otherFootnote) = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateTuple2();

        var rolloverStatus = new RolloverItemStatusViewModel { Status = RolloverDependentStatus.ValidationRequired };

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.Add(releaseSubject);
            statisticsDbContext.Footnote.AddRange(rolledOverFootnote, otherFootnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(contentReleaseVersion);
            await contentDbContext.SaveChangesAsync();
        }

        var rolloverDependentsService = new Mock<IRolloverDependentsService>(Strict);

        rolloverDependentsService
            .Setup(s => s.GetStatusesByDependentId(releaseVersion.Id, RolloverReviewItemType.Footnote))
            .ReturnsAsync(
                new Dictionary<Guid, RolloverItemStatusViewModel> { { rolledOverFootnote.Id, rolloverStatus } }
            );

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                rolloverDependentsService: rolloverDependentsService.Object
            );

            var result = await service.GetFootnotes(releaseVersion.Id);

            VerifyAllMocks(rolloverDependentsService);

            var footnotes = result.AssertRight();
            Assert.Equal(2, footnotes.Count);

            var rolledOverViewModel = Assert.Single(footnotes, footnote => footnote.Id == rolledOverFootnote.Id);
            Assert.Equal(rolledOverFootnote.Content, rolledOverViewModel.Content);
            Assert.Equal(rolloverStatus, rolledOverViewModel.RolloverStatus);
            Assert.Equivalent(
                new Dictionary<Guid, FootnoteSubjectViewModel>
                {
                    [releaseSubject.Subject.Id] = new()
                    {
                        Filters = [],
                        IndicatorGroups = [],
                        Selected = true,
                    },
                },
                rolledOverViewModel.Subjects
            );

            var otherViewModel = Assert.Single(footnotes, footnote => footnote.Id == otherFootnote.Id);
            Assert.Null(otherViewModel.RolloverStatus);
        }
    }

    [Fact]
    public async Task DeleteFootnote()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_ => _fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
                    .WithIndicatorGroups(_ =>
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
                    .GenerateList(2)
            )
            .GenerateList();

        var (subject1, subject2) = releaseSubjects.Select(rs => rs.Subject).ToTuple2();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(subject1))
            .WithFilters(subject2.Filters)
            .WithFilterGroups(subject2.Filters[0].FilterGroups)
            .WithFilterItems(subject2.Filters[0].FilterGroups[0].FilterItems)
            .WithIndicators(subject2.IndicatorGroups[0].Indicators)
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubjects);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();
        }

        var otherFootnoteReviewItem = new RolloverReviewItem
        {
            ReleaseVersionId = releaseVersion.Id,
            ItemType = RolloverReviewItemType.Footnote,
            ItemId = Guid.NewGuid(),
        };

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            contentDbContext.RolloverReviewItems.AddRange(
                new RolloverReviewItem
                {
                    ReleaseVersionId = releaseVersion.Id,
                    ItemType = RolloverReviewItemType.Footnote,
                    ItemId = footnote.Id,
                },
                otherFootnoteReviewItem
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.DeleteFootnote(releaseVersionId: releaseVersion.Id, footnoteId: footnote.Id);

            VerifyAllMocks(dataBlockService);

            result.AssertRight();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            Assert.Empty(statisticsDbContext.Footnote);
            Assert.Empty(statisticsDbContext.SubjectFootnote);
            Assert.Empty(statisticsDbContext.FilterFootnote);
            Assert.Empty(statisticsDbContext.FilterGroupFootnote);
            Assert.Empty(statisticsDbContext.FilterItemFootnote);
            Assert.Empty(statisticsDbContext.IndicatorFootnote);
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            // Only the deleted footnote's rollover review item is removed.
            Assert.Equal(otherFootnoteReviewItem.Id, Assert.Single(contentDbContext.RolloverReviewItems).Id);
        }
    }

    [Fact]
    public async Task DeleteFootnote_MultipleFootnotesHaveExpectedOrder()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
            )
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(3);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.DeleteFootnote(releaseVersionId: releaseVersion.Id, footnoteId: footnotes[0].Id);

            VerifyAllMocks(dataBlockService);

            result.AssertRight();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            Assert.Equal(2, retrievedFootnotes.Count);

            // Expect that the remaining footnotes have been reordered
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 2 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
        }
    }

    [Fact]
    public async Task DeleteFootnote_ReleaseAndFootnoteNotRelated()
    {
        var (releaseVersion, otherReleaseVersion) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion, otherReleaseVersion);
            statisticsDbContext.Footnote.Add(footnote);

            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.AddRange(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate(),
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(otherReleaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );

            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext);

            var result = await service.DeleteFootnote(
                releaseVersionId: otherReleaseVersion.Id,
                footnoteId: footnote.Id
            );

            result.AssertNotFound();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);
        }
    }

    [Fact]
    public async Task UpdateFootnote_AddCriteria()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
            )
            .Generate();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).WithOrder(1).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            contentDbContext.Files.Add(
                new File
                {
                    Id = Guid.NewGuid(),
                    RootPath = Guid.NewGuid(),
                    Filename = "data.csv",
                    Type = FileType.Data,
                    SubjectId = releaseSubject.SubjectId,
                    DataStorageVersion = DataStorageVersion.StatsDB,
                }
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.UpdateFootnote(
                releaseVersionId: releaseVersion.Id,
                footnoteId: footnote.Id,
                "Updated footnote",
                filterIds: SetOf(releaseSubject.Subject.Filters[0].Id),
                filterGroupIds: SetOf(releaseSubject.Subject.Filters[1].FilterGroups[0].Id),
                filterItemIds: SetOf(releaseSubject.Subject.Filters[2].FilterGroups[0].FilterItems[0].Id),
                indicatorIds: SetOf(releaseSubject.Subject.IndicatorGroups[0].Indicators[0].Id),
                subjectIds: SetOf(releaseSubject.Subject.Id)
            );

            result.AssertRight();
        }

        VerifyAllMocks(dataBlockService);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal("Updated footnote", savedFootnote.Content);
            Assert.Equal(1, savedFootnote.Order);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);

            var savedSubjectFootnote = Assert.Single(statisticsDbContext.SubjectFootnote);
            Assert.Equal(releaseSubject.Subject.Id, savedSubjectFootnote.SubjectId);
            Assert.Equal(footnote.Id, savedSubjectFootnote.FootnoteId);

            var savedFilterFootnote = Assert.Single(statisticsDbContext.FilterFootnote);
            Assert.Equal(releaseSubject.Subject.Filters[0].Id, savedFilterFootnote.FilterId);
            Assert.Equal(footnote.Id, savedFilterFootnote.FootnoteId);
            Assert.Equal(releaseSubject.Subject.Id, savedFilterFootnote.SubjectId);

            var savedFilterGroupFootnote = Assert.Single(statisticsDbContext.FilterGroupFootnote);
            Assert.Equal(releaseSubject.Subject.Filters[1].FilterGroups[0].Id, savedFilterGroupFootnote.FilterGroupId);
            Assert.Equal(footnote.Id, savedFilterGroupFootnote.FootnoteId);
            Assert.Equal(releaseSubject.Subject.Filters[1].Id, savedFilterGroupFootnote.FilterId);
            Assert.Equal(releaseSubject.Subject.Id, savedFilterGroupFootnote.SubjectId);

            var savedFilterItemFootnote = Assert.Single(statisticsDbContext.FilterItemFootnote);
            Assert.Equal(
                releaseSubject.Subject.Filters[2].FilterGroups[0].FilterItems[0].Id,
                savedFilterItemFootnote.FilterItemId
            );
            Assert.Equal(footnote.Id, savedFilterItemFootnote.FootnoteId);
            Assert.Equal(releaseSubject.Subject.Filters[2].FilterGroups[0].Id, savedFilterItemFootnote.FilterGroupId);
            Assert.Equal(releaseSubject.Subject.Filters[2].Id, savedFilterItemFootnote.FilterId);
            Assert.Equal(releaseSubject.Subject.Id, savedFilterItemFootnote.SubjectId);

            var savedIndicatorFootnote = Assert.Single(statisticsDbContext.IndicatorFootnote);
            Assert.Equal(
                releaseSubject.Subject.IndicatorGroups[0].Indicators[0].Id,
                savedIndicatorFootnote.IndicatorId
            );
            Assert.Equal(footnote.Id, savedIndicatorFootnote.FootnoteId);
            Assert.Equal(releaseSubject.Subject.IndicatorGroups[0].Id, savedIndicatorFootnote.IndicatorGroupId);
            Assert.Equal(releaseSubject.Subject.Id, savedIndicatorFootnote.SubjectId);
        }
    }

    [Fact]
    public async Task UpdateFootnote_RemoveCriteria()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
            )
            .Generate();

        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).WithOrder(1).Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.UpdateFootnote(
                releaseVersionId: releaseVersion.Id,
                footnoteId: footnote.Id,
                "Updated footnote",
                filterIds: SetOf<Guid>(),
                filterGroupIds: SetOf<Guid>(),
                filterItemIds: SetOf<Guid>(),
                indicatorIds: SetOf<Guid>(),
                subjectIds: SetOf<Guid>()
            );

            result.AssertRight();
        }

        VerifyAllMocks(dataBlockService);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal("Updated footnote", savedFootnote.Content);
            Assert.Equal(1, savedFootnote.Order);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);

            Assert.Empty(statisticsDbContext.SubjectFootnote);
            Assert.Empty(statisticsDbContext.FilterFootnote);
            Assert.Empty(statisticsDbContext.FilterGroupFootnote);
            Assert.Empty(statisticsDbContext.FilterItemFootnote);
            Assert.Empty(statisticsDbContext.IndicatorFootnote);
        }
    }

    [Fact]
    public async Task UpdateFootnote_RetainCriteria()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
                    .WithIndicatorGroups(
                        _fixture
                            .DefaultIndicatorGroup()
                            .WithIndicators(_fixture.DefaultIndicator().Generate(1))
                            .Generate(1)
                    )
            )
            .Generate();

        var subject = releaseSubject.Subject;
        var filter = subject.Filters[0];
        var filterGroup = subject.Filters[1].FilterGroups[0];
        var filterItem = subject.Filters[2].FilterGroups[0].FilterItems[0];
        var indicator = subject.IndicatorGroups[0].Indicators[0];

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithOrder(1)
            .WithFilters([filter])
            .WithFilterGroups([filterGroup])
            .WithFilterItems([filterItem])
            .WithIndicators([indicator])
            .WithSubjects([subject])
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            contentDbContext.Files.Add(
                new File
                {
                    Id = Guid.NewGuid(),
                    RootPath = Guid.NewGuid(),
                    Filename = "data.csv",
                    Type = FileType.Data,
                    SubjectId = releaseSubject.SubjectId,
                    DataStorageVersion = DataStorageVersion.StatsDB,
                }
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.UpdateFootnote(
                releaseVersionId: releaseVersion.Id,
                footnoteId: footnote.Id,
                "Updated footnote",
                filterIds: SetOf(filter.Id),
                filterGroupIds: SetOf(filterGroup.Id),
                filterItemIds: SetOf(filterItem.Id),
                indicatorIds: SetOf(indicator.Id),
                subjectIds: SetOf(subject.Id)
            );

            result.AssertRight();
        }

        VerifyAllMocks(dataBlockService);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal("Updated footnote", savedFootnote.Content);
            Assert.Equal(1, savedFootnote.Order);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);

            var savedSubjectFootnote = Assert.Single(statisticsDbContext.SubjectFootnote);
            Assert.Equal(subject.Id, savedSubjectFootnote.SubjectId);
            Assert.Equal(footnote.Id, savedSubjectFootnote.FootnoteId);

            var savedFilterFootnote = Assert.Single(statisticsDbContext.FilterFootnote);
            Assert.Equal(filter.Id, savedFilterFootnote.FilterId);
            Assert.Equal(footnote.Id, savedFilterFootnote.FootnoteId);
            Assert.Equal(subject.Id, savedFilterFootnote.SubjectId);

            var savedFilterGroupFootnote = Assert.Single(statisticsDbContext.FilterGroupFootnote);
            Assert.Equal(filterGroup.Id, savedFilterGroupFootnote.FilterGroupId);
            Assert.Equal(footnote.Id, savedFilterGroupFootnote.FootnoteId);
            Assert.Equal(subject.Filters[1].Id, savedFilterGroupFootnote.FilterId);
            Assert.Equal(subject.Id, savedFilterGroupFootnote.SubjectId);

            var savedFilterItemFootnote = Assert.Single(statisticsDbContext.FilterItemFootnote);
            Assert.Equal(filterItem.Id, savedFilterItemFootnote.FilterItemId);
            Assert.Equal(footnote.Id, savedFilterItemFootnote.FootnoteId);
            Assert.Equal(subject.Filters[2].FilterGroups[0].Id, savedFilterItemFootnote.FilterGroupId);
            Assert.Equal(subject.Filters[2].Id, savedFilterItemFootnote.FilterId);
            Assert.Equal(subject.Id, savedFilterItemFootnote.SubjectId);

            var savedIndicatorFootnote = Assert.Single(statisticsDbContext.IndicatorFootnote);
            Assert.Equal(indicator.Id, savedIndicatorFootnote.IndicatorId);
            Assert.Equal(footnote.Id, savedIndicatorFootnote.FootnoteId);
            Assert.Equal(subject.IndicatorGroups[0].Id, savedIndicatorFootnote.IndicatorGroupId);
            Assert.Equal(subject.Id, savedIndicatorFootnote.SubjectId);
        }
    }

    [Fact]
    public async Task UpdateFootnote_ReplaceOverlappingCriteria()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var subject = _fixture
            .DefaultSubject()
            .WithFilters(_fixture.DefaultFilter(filterGroupCount: 2, filterItemCount: 2).Generate(3))
            .WithIndicatorGroups(
                _fixture.DefaultIndicatorGroup().WithIndicators(_fixture.DefaultIndicator().Generate(3)).Generate(1)
            )
            .Generate();

        var (otherSubject1, otherSubject2) = _fixture.DefaultSubject().GenerateTuple2();

        var releaseSubjects = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects([subject, otherSubject1, otherSubject2])
            .GenerateList(3);

        var filters = subject.Filters;
        var filterGroups = filters[0].FilterGroups;
        var filterItems = filters[0].FilterGroups.SelectMany(filterGroup => filterGroup.FilterItems).ToList();
        var indicatorGroup = subject.IndicatorGroups[0];
        var indicators = indicatorGroup.Indicators;

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithOrder(1)
            .WithFilters([filters[0], filters[1]])
            .WithFilterGroups([filterGroups[0], filterGroups[1]])
            .WithFilterItems([filterItems[0], filterItems[1]])
            .WithIndicators([indicators[0], indicators[1]])
            .WithSubjects([subject, otherSubject1])
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubjects);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            contentDbContext.Files.AddRange(
                releaseSubjects.Select(releaseSubject => new File
                {
                    Id = Guid.NewGuid(),
                    RootPath = Guid.NewGuid(),
                    Filename = "data.csv",
                    Type = FileType.Data,
                    SubjectId = releaseSubject.SubjectId,
                    DataStorageVersion = DataStorageVersion.StatsDB,
                })
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(
                statisticsDbContext,
                contentDbContext,
                dataBlockService: dataBlockService.Object
            );

            var result = await service.UpdateFootnote(
                releaseVersionId: releaseVersion.Id,
                footnoteId: footnote.Id,
                "Updated footnote",
                filterIds: SetOf(filters[1].Id, filters[2].Id),
                filterGroupIds: SetOf(filterGroups[1].Id, filters[1].FilterGroups[0].Id),
                filterItemIds: SetOf(filterItems[1].Id, filterItems[2].Id),
                indicatorIds: SetOf(indicators[1].Id, indicators[2].Id),
                subjectIds: SetOf(otherSubject1.Id, otherSubject2.Id)
            );

            result.AssertRight();
        }

        VerifyAllMocks(dataBlockService);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal("Updated footnote", savedFootnote.Content);
            Assert.Equal(1, savedFootnote.Order);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);

            Assert.Equal(
                SetOf((footnote.Id, otherSubject1.Id), (footnote.Id, otherSubject2.Id)),
                statisticsDbContext
                    .SubjectFootnote.AsEnumerable()
                    .Select(sf => (sf.FootnoteId, sf.SubjectId))
                    .ToHashSet()
            );

            Assert.Equal(
                SetOf((footnote.Id, filters[1].Id, subject.Id), (footnote.Id, filters[2].Id, subject.Id)),
                statisticsDbContext
                    .FilterFootnote.AsEnumerable()
                    .Select(ff => (ff.FootnoteId, ff.FilterId, ff.SubjectId))
                    .ToHashSet()
            );

            Assert.Equal(
                SetOf(
                    (footnote.Id, filterGroups[1].Id, filters[0].Id, subject.Id),
                    (footnote.Id, filters[1].FilterGroups[0].Id, filters[1].Id, subject.Id)
                ),
                statisticsDbContext
                    .FilterGroupFootnote.AsEnumerable()
                    .Select(fgf => (fgf.FootnoteId, fgf.FilterGroupId, fgf.FilterId, fgf.SubjectId))
                    .ToHashSet()
            );

            Assert.Equal(
                SetOf(
                    (footnote.Id, filterItems[1].Id, filterGroups[0].Id, filters[0].Id, subject.Id),
                    (footnote.Id, filterItems[2].Id, filterGroups[1].Id, filters[0].Id, subject.Id)
                ),
                statisticsDbContext
                    .FilterItemFootnote.AsEnumerable()
                    .Select(fif => (fif.FootnoteId, fif.FilterItemId, fif.FilterGroupId, fif.FilterId, fif.SubjectId))
                    .ToHashSet()
            );

            Assert.Equal(
                SetOf(
                    (footnote.Id, indicators[1].Id, indicatorGroup.Id, subject.Id),
                    (footnote.Id, indicators[2].Id, indicatorGroup.Id, subject.Id)
                ),
                statisticsDbContext
                    .IndicatorFootnote.AsEnumerable()
                    .Select(inf => (inf.FootnoteId, inf.IndicatorId, inf.IndicatorGroupId, inf.SubjectId))
                    .ToHashSet()
            );
        }
    }

    [Fact]
    public async Task UpdateFootnote_ReleaseAndFootnoteNotRelated()
    {
        var (releaseVersion, otherReleaseVersion) = _fixture.DefaultStatsReleaseVersion().GenerateTuple2();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.AddRange(releaseVersion, otherReleaseVersion);
            statisticsDbContext.ReleaseSubject.Add(releaseSubject);
            statisticsDbContext.Footnote.Add(footnote);

            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.AddRange(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate(),
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(otherReleaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );

            await contentDbContext.SaveChangesAsync();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var service = SetupFootnoteService(statisticsDbContext, contentDbContext);

            var result = await service.UpdateFootnote(
                releaseVersionId: otherReleaseVersion.Id,
                footnoteId: footnote.Id,
                "Updated footnote",
                filterIds: SetOf<Guid>(),
                filterGroupIds: SetOf<Guid>(),
                filterItemIds: SetOf<Guid>(),
                indicatorIds: SetOf<Guid>(),
                subjectIds: SetOf<Guid>()
            );

            result.AssertNotFound();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedFootnote = Assert.Single(statisticsDbContext.Footnote);
            Assert.Equal(footnote.Id, savedFootnote.Id);
            Assert.Equal("Footnote 0 :: Content", savedFootnote.Content);
            Assert.Equal(releaseVersion.Id, savedFootnote.ReleaseVersionId);

            var savedSubjectFootnote = Assert.Single(statisticsDbContext.SubjectFootnote);
            Assert.Equal(releaseSubject.Subject.Id, savedSubjectFootnote.SubjectId);
            Assert.Equal(footnote.Id, savedSubjectFootnote.FootnoteId);
        }
    }

    [Fact]
    public async Task UpdateFootnotes()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
            )
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(3);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        var dataBlockService = new Mock<IDataBlockService>(Strict);

        dataBlockService.Setup(mock => mock.InvalidateCachedDataBlocks(releaseVersion.Id)).Returns(Task.CompletedTask);

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataBlockService: dataBlockService.Object
            );

            // Create a request with identical footnotes but in a new order
            var request = new FootnotesUpdateRequest
            {
                FootnoteIds = ListOf(footnotes[2].Id, footnotes[0].Id, footnotes[1].Id),
            };

            var result = await service.UpdateFootnotes(releaseVersion.Id, request);

            VerifyAllMocks(dataBlockService);

            result.AssertRight();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            Assert.Equal(3, retrievedFootnotes.Count);

            // Check the footnotes have been reordered
            Assert.Equal("Footnote 2 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 0 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[2].Content);
            Assert.Equal(2, retrievedFootnotes[2].Order);
        }
    }

    [Fact]
    public async Task UpdateFootnotes_ReleaseNotFound()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
            )
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(2);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(new Content.Model.ReleaseVersion { Id = releaseVersion.Id });
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext
            );

            // Attempt to update the footnotes but use a different release id
            var result = await service.UpdateFootnotes(
                Guid.NewGuid(),
                new FootnotesUpdateRequest { FootnoteIds = ListOf(footnotes[0].Id, footnotes[1].Id) }
            );

            result.AssertNotFound();
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            // Verify that the footnotes remain untouched
            Assert.Equal(2, retrievedFootnotes.Count);
            Assert.Equal("Footnote 0 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
        }
    }

    [Fact]
    public async Task UpdateFootnotes_FootnoteMissing()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
            )
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(2);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext
            );

            // Request has the first footnote id missing
            var request = new FootnotesUpdateRequest { FootnoteIds = ListOf(footnotes[1].Id) };

            var result = await service.UpdateFootnotes(releaseVersion.Id, request);

            result.AssertBadRequest(FootnotesDifferFromReleaseFootnotes);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            // Verify that the footnotes remain untouched
            Assert.Equal(2, retrievedFootnotes.Count);
            Assert.Equal("Footnote 0 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
        }
    }

    [Fact]
    public async Task UpdateFootnotes_FootnoteNotForRelease()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(
                _fixture
                    .DefaultSubject()
                    .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(2))
            )
            .Generate();

        var footnotes = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects(ListOf(releaseSubject.Subject))
            .GenerateList(2);

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject);
            statisticsDbContext.Footnote.AddRange(footnotes);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            await contentDbContext.SaveChangesAsync();
        }

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var service = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext
            );

            // Request has a footnote id not for this release
            var request = new FootnotesUpdateRequest
            {
                FootnoteIds = ListOf(footnotes[1].Id, footnotes[0].Id, Guid.NewGuid()),
            };

            var result = await service.UpdateFootnotes(releaseVersion.Id, request);

            result.AssertBadRequest(FootnotesDifferFromReleaseFootnotes);
        }

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var retrievedFootnotes = await statisticsDbContext.Footnote.OrderBy(f => f.Order).ToListAsync();

            // Verify that the footnotes remain untouched
            Assert.Equal(2, retrievedFootnotes.Count);
            Assert.Equal("Footnote 0 :: Content", retrievedFootnotes[0].Content);
            Assert.Equal(0, retrievedFootnotes[0].Order);
            Assert.Equal("Footnote 1 :: Content", retrievedFootnotes[1].Content);
            Assert.Equal(1, retrievedFootnotes[1].Order);
        }
    }

    private async Task SeedDatabase(
        string contextId,
        ReleaseVersion releaseVersion,
        IReadOnlyList<Subject>? subjects = null,
        IReadOnlyList<ReleaseSubject>? releaseSubjects = null,
        IReadOnlyList<Footnote>? footnotes = null
    )
    {
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);

            if (!subjects.IsNullOrEmpty())
            {
                statisticsDbContext.Subject.AddRange(subjects!);
            }

            if (!releaseSubjects.IsNullOrEmpty())
            {
                statisticsDbContext.ReleaseSubject.AddRange(releaseSubjects!);
            }

            if (!footnotes.IsNullOrEmpty())
            {
                statisticsDbContext.Footnote.AddRange(footnotes!);
            }

            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );

            if (!subjects.IsNullOrEmpty())
            {
                contentDbContext.Files.AddRange(
                    subjects!.Select(subject => new File
                    {
                        Id = Guid.NewGuid(),
                        RootPath = Guid.NewGuid(),
                        Filename = "data.csv",
                        Type = FileType.Data,
                        SubjectId = subject.Id,
                        DataStorageVersion = DataStorageVersion.StatsDB,
                    })
                );
            }

            await contentDbContext.SaveChangesAsync();
        }
    }

    private static async Task<Either<ActionResult, FootnoteViewModel>> CreateFootnoteWithConfiguration(
        Guid releaseVersionId,
        string contextId,
        string content = "",
        IReadOnlySet<Guid>? filterIds = null,
        IReadOnlySet<Guid>? filterGroupIds = null,
        IReadOnlySet<Guid>? filterItemIds = null,
        IReadOnlySet<Guid>? indicatorIds = null,
        IReadOnlySet<Guid>? subjectIds = null,
        IStorageDataSetResolver? storageDataSetResolver = null
    )
    {
        filterIds ??= SetOf<Guid>();
        filterGroupIds ??= SetOf<Guid>();
        filterItemIds ??= SetOf<Guid>();
        indicatorIds ??= SetOf<Guid>();
        subjectIds ??= SetOf<Guid>();

        var dataBlockService = new Mock<IDataBlockService>();
        dataBlockService.Setup(dbs => dbs.InvalidateCachedDataBlocks(releaseVersionId)).Verifiable();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var footnoteService = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataBlockService: dataBlockService.Object,
                storageDataSetResolver: storageDataSetResolver
            );

            return await footnoteService.CreateFootnote(
                releaseVersionId,
                content,
                filterIds,
                filterGroupIds,
                filterItemIds,
                indicatorIds,
                subjectIds
            );
        }
    }

    private static async Task<Either<ActionResult, FootnoteViewModel>> UpdateFootnoteWithConfiguration(
        Guid releaseVersionId,
        Guid footnoteId,
        string contextId,
        string content = "",
        IReadOnlySet<Guid>? filterIds = null,
        IReadOnlySet<Guid>? filterGroupIds = null,
        IReadOnlySet<Guid>? filterItemIds = null,
        IReadOnlySet<Guid>? indicatorIds = null,
        IReadOnlySet<Guid>? subjectIds = null
    )
    {
        filterIds ??= SetOf<Guid>();
        filterGroupIds ??= SetOf<Guid>();
        filterItemIds ??= SetOf<Guid>();
        indicatorIds ??= SetOf<Guid>();
        subjectIds ??= SetOf<Guid>();

        var dataBlockService = new Mock<IDataBlockService>();
        dataBlockService.Setup(dbs => dbs.InvalidateCachedDataBlocks(releaseVersionId)).Verifiable();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var footnoteService = SetupFootnoteService(
                contentDbContext: contentDbContext,
                statisticsDbContext: statisticsDbContext,
                dataBlockService: dataBlockService.Object
            );

            return await footnoteService.UpdateFootnote(
                releaseVersionId,
                footnoteId,
                content,
                filterIds,
                filterGroupIds,
                filterItemIds,
                indicatorIds,
                subjectIds
            );
        }
    }

    private static FootnoteService SetupFootnoteService(
        StatisticsDbContext statisticsDbContext,
        ContentDbContext? contentDbContext = null,
        IPersistenceHelper<ContentDbContext>? contentPersistenceHelper = null,
        IUserService? userService = null,
        IDataBlockService? dataBlockService = null,
        IReleaseSubjectRepository? releaseSubjectRepository = null,
        IPersistenceHelper<StatisticsDbContext>? statisticsPersistenceHelper = null,
        IStorageDataSetResolver? storageDataSetResolver = null,
        IRolloverReviewService? rolloverReviewService = null,
        IRolloverDependentsService? rolloverDependentsService = null
    )
    {
        var contentContext = contentDbContext ?? new Mock<ContentDbContext>().Object;

        var footnoteRepository = new FootnoteRepository(statisticsDbContext);

        rolloverReviewService ??= contentDbContext is null
            ? Mock.Of<IRolloverReviewService>()
            : new RolloverReviewService(contentDbContext);

        return new FootnoteService(
            statisticsDbContext,
            contentPersistenceHelper ?? new PersistenceHelper<ContentDbContext>(contentContext),
            userService ?? AlwaysTrueUserService().Object,
            dataBlockService ?? Mock.Of<IDataBlockService>(Strict),
            footnoteRepository,
            releaseSubjectRepository ?? new ReleaseSubjectRepository(statisticsDbContext),
            statisticsPersistenceHelper ?? new PersistenceHelper<StatisticsDbContext>(statisticsDbContext),
            storageDataSetResolver ?? BuildStorageDataSetResolver(contentContext, statisticsDbContext),
            rolloverReviewService,
            rolloverDependentsService
                ?? (
                    contentDbContext is null
                        ? Mock.Of<IRolloverDependentsService>()
                        : new RolloverDependentsService(contentDbContext, statisticsDbContext, rolloverReviewService)
                )
        );
    }
}
