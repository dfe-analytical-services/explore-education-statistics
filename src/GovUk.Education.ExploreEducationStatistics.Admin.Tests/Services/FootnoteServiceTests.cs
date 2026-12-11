#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Requests;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Validators;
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
using Microsoft.Extensions.Logging;
using Moq;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;
using static GovUk.Education.ExploreEducationStatistics.Admin.Validators.ValidationErrorMessages;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Model.Tests.Utils.StatisticsDbUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Storage.Tests.Utils.StorageDataSetTestUtils;
using static Moq.MockBehavior;
using DataImportStatus = GovUk.Education.ExploreEducationStatistics.Content.Model.DataImportStatus;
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
        var subjectFootnote = Assert.Single(footnote.Subjects);
        Assert.Equal(subject.Id, subjectFootnote.SubjectId);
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
        var filterFootnote = Assert.Single(footnote.Filters);
        Assert.Equal(filter.Id, filterFootnote.FilterId);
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
        var filterGroupFootnote = Assert.Single(footnote.FilterGroups);
        Assert.Equal(filterGroup.Id, filterGroupFootnote.FilterGroupId);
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
        var filterItemFootnote = Assert.Single(footnote.FilterItems);
        Assert.Equal(filterItem.Id, filterItemFootnote.FilterItemId);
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
        var indicatorFootnote = Assert.Single(footnote.Indicators);
        Assert.Equal(indicator.Id, indicatorFootnote.IndicatorId);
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
        var subjectFootnote = Assert.Single(footnote.Subjects);
        var filterFootnote = Assert.Single(footnote.Filters);
        var filterGroupFootnote = Assert.Single(footnote.FilterGroups);
        var filterItemFootnote = Assert.Single(footnote.FilterItems);
        var indicatorFootnote = Assert.Single(footnote.Indicators);
        Assert.Equal(subject2.Id, subjectFootnote.SubjectId);
        Assert.Equal(filter.Id, filterFootnote.FilterId);
        Assert.Equal(filterGroup.Id, filterGroupFootnote.FilterGroupId);
        Assert.Equal(filterItem.Id, filterItemFootnote.FilterItemId);
        Assert.Equal(indicator.Id, indicatorFootnote.IndicatorId);
        Assert.Equal(subject1.Id, filterFootnote.SubjectId);
        Assert.Equal(subject1.Id, filterGroupFootnote.SubjectId);
        Assert.Equal(subject1.Id, filterItemFootnote.SubjectId);
        Assert.Equal(subject1.Id, indicatorFootnote.SubjectId);
        Assert.Equal(filter.Id, filterGroupFootnote.FilterId);
        Assert.Equal(filterGroup.Id, filterItemFootnote.FilterGroupId);
        Assert.Equal(filter.Id, filterItemFootnote.FilterId);
        Assert.Equal(indicatorGroup.Id, indicatorFootnote.IndicatorGroupId);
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

        var filterFootnote = Assert.Single(footnote.Filters);
        Assert.Equal(subject1Filter.Id, filterFootnote.FilterId);
        Assert.Equal(subject1.Id, filterFootnote.SubjectId);

        var filterGroupFootnote = Assert.Single(footnote.FilterGroups);
        Assert.Equal(subject2FilterGroup.Id, filterGroupFootnote.FilterGroupId);
        Assert.Equal(subject2Filter.Id, filterGroupFootnote.FilterId);
        Assert.Equal(subject2.Id, filterGroupFootnote.SubjectId);

        Assert.Equal(2, footnote.FilterItems.Count);
        var subject1FilterItemFootnote = Assert.Single(footnote.FilterItems, fi =>
            fi.FilterItemId == subject1FilterItem.Id
        );
        Assert.Equal(subject1FilterGroup.Id, subject1FilterItemFootnote.FilterGroupId);
        Assert.Equal(subject1Filter.Id, subject1FilterItemFootnote.FilterId);
        Assert.Equal(subject1.Id, subject1FilterItemFootnote.SubjectId);
        var subject2FilterItemFootnote = Assert.Single(footnote.FilterItems, fi =>
            fi.FilterItemId == subject2FilterItem.Id
        );
        Assert.Equal(subject2FilterGroup.Id, subject2FilterItemFootnote.FilterGroupId);
        Assert.Equal(subject2Filter.Id, subject2FilterItemFootnote.FilterId);
        Assert.Equal(subject2.Id, subject2FilterItemFootnote.SubjectId);

        var indicatorFootnote = Assert.Single(footnote.Indicators);
        Assert.Equal(subject2Indicator.Id, indicatorFootnote.IndicatorId);
        Assert.Equal(subject2IndicatorGroup.Id, indicatorFootnote.IndicatorGroupId);
        Assert.Equal(subject2.Id, indicatorFootnote.SubjectId);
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

        var filterFootnote = Assert.Single(footnote.Filters);
        Assert.Equal(subject2Filter.Id, filterFootnote.FilterId);
        Assert.Equal(subject2.Id, filterFootnote.SubjectId);

        var filterItemFootnote = Assert.Single(footnote.FilterItems);
        Assert.Equal(subject1FilterItem.Id, filterItemFootnote.FilterItemId);
        Assert.Equal(subject1.Id, filterItemFootnote.SubjectId);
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
        var subjectFootnote = Assert.Single(updatedFootnote.Subjects);
        Assert.Equal(subject.Id, subjectFootnote.SubjectId);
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
        var filterFootnote = Assert.Single(updatedFootnote.Filters);
        Assert.Equal(filter.Id, filterFootnote.FilterId);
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
        var filterGroupFootnote = Assert.Single(updatedFootnote.FilterGroups);
        Assert.Equal(filterGroup.Id, filterGroupFootnote.FilterGroupId);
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
        var filteritemFootnote = Assert.Single(updatedFootnote.FilterItems);
        Assert.Equal(filterItem.Id, filteritemFootnote.FilterItemId);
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
        var indicatorFootnote = Assert.Single(updatedFootnote.Indicators);
        Assert.Equal(indicator.Id, indicatorFootnote.IndicatorId);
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
        var subjectFootnote = Assert.Single(updatedFootnote.Subjects);
        var filterFootnote = Assert.Single(updatedFootnote.Filters);
        var filterGroupFootnote = Assert.Single(updatedFootnote.FilterGroups);
        var filterItemFootnote = Assert.Single(updatedFootnote.FilterItems);
        var indicatorFootnote = Assert.Single(updatedFootnote.Indicators);
        Assert.Equal(subject2.Id, subjectFootnote.SubjectId);
        Assert.Equal(filter.Id, filterFootnote.FilterId);
        Assert.Equal(filterGroup.Id, filterGroupFootnote.FilterGroupId);
        Assert.Equal(filterItem.Id, filterItemFootnote.FilterItemId);
        Assert.Equal(indicator.Id, indicatorFootnote.IndicatorId);
        Assert.Equal(subject1.Id, filterFootnote.SubjectId);
        Assert.Equal(subject1.Id, filterGroupFootnote.SubjectId);
        Assert.Equal(subject1.Id, filterItemFootnote.SubjectId);
        Assert.Equal(subject1.Id, indicatorFootnote.SubjectId);
        Assert.Equal(filter.Id, filterGroupFootnote.FilterId);
        Assert.Equal(filterGroup.Id, filterItemFootnote.FilterGroupId);
        Assert.Equal(filter.Id, filterItemFootnote.FilterId);
        Assert.Equal(indicatorGroup.Id, indicatorFootnote.IndicatorGroupId);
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

        var filterFootnote = Assert.Single(updatedFootnote.Filters);
        Assert.Equal(subject1Filter.Id, filterFootnote.FilterId);
        Assert.Equal(subject1.Id, filterFootnote.SubjectId);

        var filterGroupFootnote = Assert.Single(updatedFootnote.FilterGroups);
        Assert.Equal(subject2FilterGroup.Id, filterGroupFootnote.FilterGroupId);
        Assert.Equal(subject2Filter.Id, filterGroupFootnote.FilterId);
        Assert.Equal(subject2.Id, filterGroupFootnote.SubjectId);

        Assert.Equal(2, updatedFootnote.FilterItems.Count);
        var subject1FilterItemFootnote = Assert.Single(updatedFootnote.FilterItems, fi =>
            fi.FilterItemId == subject1FilterItem.Id
        );
        Assert.Equal(subject1FilterGroup.Id, subject1FilterItemFootnote.FilterGroupId);
        Assert.Equal(subject1Filter.Id, subject1FilterItemFootnote.FilterId);
        Assert.Equal(subject1.Id, subject1FilterItemFootnote.SubjectId);
        var subject2FilterItemFootnote = Assert.Single(updatedFootnote.FilterItems, fi =>
            fi.FilterItemId == subject2FilterItem.Id
        );
        Assert.Equal(subject2FilterGroup.Id, subject2FilterItemFootnote.FilterGroupId);
        Assert.Equal(subject2Filter.Id, subject2FilterItemFootnote.FilterId);
        Assert.Equal(subject2.Id, subject2FilterItemFootnote.SubjectId);

        var indicatorFootnote = Assert.Single(updatedFootnote.Indicators);
        Assert.Equal(subject2Indicator.Id, indicatorFootnote.IndicatorId);
        Assert.Equal(subject2IndicatorGroup.Id, indicatorFootnote.IndicatorGroupId);
        Assert.Equal(subject2.Id, indicatorFootnote.SubjectId);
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
    public async Task CreateFootnote_NoSubjectsFiltersOrIndicators_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(contextId, releaseVersion);

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId);

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteMustHaveSubjectsFiltersOrIndicators(),
        ]);
    }

    [Fact]
    public async Task UpdateFootnote_NoSubjectsFiltersOrIndicators_ReturnsValidationResult()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var footnote = _fixture.DefaultFootnote().WithReleaseVersion(releaseVersion).Generate();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(contextId, releaseVersion, footnotes: ListOf(footnote));

        var result = await UpdateFootnoteWithConfiguration(releaseVersion.Id, footnote.Id, contextId);

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteMustHaveSubjectsFiltersOrIndicators(),
        ]);
    }

    [Theory]
    [InlineData(DataImportStatus.STAGE_2, false)]
    [InlineData(DataImportStatus.COMPLETE, true)]
    public async Task CreateFootnote_SubjectImportIncompleteOrReplacing_ReturnsValidationResult(
        DataImportStatus importStatus,
        bool isReplacement
    )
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
            releaseSubjects: ListOf(releaseSubject),
            importStatus: importStatus,
            replacingId: isReplacement ? Guid.NewGuid() : null
        );

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId, subjectIds: SetOf(subject.Id));

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [subject.Id]),
        ]);
    }

    [Theory]
    [InlineData(DataImportStatus.STAGE_2, false)]
    [InlineData(DataImportStatus.COMPLETE, true)]
    public async Task CreateFootnote_FilterOfSubjectImportIncompleteOrReplacing_ReturnsValidationResult(
        DataImportStatus importStatus,
        bool isReplacement
    )
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var filter = _fixture.DefaultFilter().Generate();
        var subject = _fixture.DefaultSubject().WithFilters(ListOf(filter)).Generate();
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
            importStatus: importStatus,
            replacingId: isReplacement ? Guid.NewGuid() : null
        );

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId, filterIds: SetOf(filter.Id));

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteFilterOrIndicatorNotAttachedToRelease(
                releaseVersion.Id,
                unlinkedFilterIds: [filter.Id],
                unlinkedFilterGroupIds: [],
                unlinkedFilterItemIds: [],
                unlinkedIndicatorIds: []
            ),
        ]);
    }

    [Theory]
    [InlineData(DataImportStatus.STAGE_2, false)]
    [InlineData(DataImportStatus.COMPLETE, true)]
    public async Task UpdateFootnote_SubjectImportIncompleteOrReplacing_ReturnsValidationResult(
        DataImportStatus importStatus,
        bool isReplacement
    )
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
            footnotes: ListOf(footnote),
            importStatus: importStatus,
            replacingId: isReplacement ? Guid.NewGuid() : null
        );

        var result = await UpdateFootnoteWithConfiguration(
            releaseVersion.Id,
            footnote.Id,
            contextId,
            subjectIds: SetOf(subject.Id)
        );

        result.AssertBadRequestWithErrorViewModels([
            ValidationMessages.GenerateErrorFootnoteSubjectNotAttachedToRelease(releaseVersion.Id, [subject.Id]),
        ]);
    }

    [Fact]
    public async Task CreateFootnote_SubjectBeingReplaced_CreatesFootnoteWithCorrectLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();
        var (subject, replacementSubject) = _fixture.DefaultSubject().GenerateTuple2();
        var (releaseSubject, replacementReleaseSubject) = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubjects([subject, replacementSubject])
            .GenerateTuple2();

        var contextId = Guid.NewGuid().ToString();

        await SeedDatabase(
            contextId,
            releaseVersion,
            subjects: ListOf(subject, replacementSubject),
            releaseSubjects: ListOf(releaseSubject, replacementReleaseSubject)
        );

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            var originalFile = await contentDbContext.Files.SingleAsync(file => file.SubjectId == subject.Id);
            var replacementFile = await contentDbContext.Files.SingleAsync(file =>
                file.SubjectId == replacementSubject.Id
            );
            originalFile.ReplacedById = replacementFile.Id;
            replacementFile.ReplacingId = originalFile.Id;
            await contentDbContext.SaveChangesAsync();
        }

        var result = await CreateFootnoteWithConfiguration(releaseVersion.Id, contextId, subjectIds: SetOf(subject.Id));

        var footnote = result.AssertRight();
        Assert.Equal(subject.Id, Assert.Single(footnote.Subjects).SubjectId);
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
            AddDataFiles(contentDbContext, releaseVersion.Id, [releaseSubject.Subject], attachToReleaseVersion: true);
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

            // Check that the created footnote is assigned the next order in sequence
            Assert.Equal("New Footnote", result.Content);
            Assert.Equal(2, result.Order);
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

            Assert.Equal(releaseVersion.Id, retrievedFootnote.ReleaseVersionId);

            Assert.Single(retrievedFootnote.Subjects);
            Assert.Equal(releaseSubject.Subject.Id, retrievedFootnote.Subjects.First().SubjectId);

            Assert.Single(retrievedFootnote.Filters);
            Assert.Equal(releaseSubject.Subject.Filters[0].Id, retrievedFootnote.Filters.First().FilterId);
            Assert.Equal(releaseSubject.Subject.Id, retrievedFootnote.Filters.First().SubjectId);

            var filterGroupLink = Assert.Single(retrievedFootnote.FilterGroups);
            Assert.Equal(releaseSubject.Subject.Filters[0].FilterGroups[0].Id, filterGroupLink.FilterGroupId);
            Assert.Equal(releaseSubject.Subject.Filters[0].Id, filterGroupLink.FilterId);
            Assert.Equal(releaseSubject.Subject.Id, filterGroupLink.SubjectId);

            var filterItemLink = Assert.Single(retrievedFootnote.FilterItems);
            Assert.Equal(
                releaseSubject.Subject.Filters[0].FilterGroups[0].FilterItems[0].Id,
                filterItemLink.FilterItemId
            );
            Assert.Equal(releaseSubject.Subject.Filters[0].FilterGroups[0].Id, filterItemLink.FilterGroupId);
            Assert.Equal(releaseSubject.Subject.Filters[0].Id, filterItemLink.FilterId);
            Assert.Equal(releaseSubject.Subject.Id, filterItemLink.SubjectId);

            var indicatorLink = Assert.Single(retrievedFootnote.Indicators);
            Assert.Equal(releaseSubject.Subject.IndicatorGroups[0].Indicators[0].Id, indicatorLink.IndicatorId);
            Assert.Equal(releaseSubject.Subject.IndicatorGroups[0].Id, indicatorLink.IndicatorGroupId);
            Assert.Equal(releaseSubject.Subject.Id, indicatorLink.SubjectId);
        }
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
    public async Task GetFootnote_FootnoteNotFound()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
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

            var result = await service.GetFootnote(releaseVersion.Id, Guid.NewGuid());

            result.AssertNotFound();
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
            AddDataFiles(contentDbContext, releaseVersion.Id, [releaseSubject.Subject], attachToReleaseVersion: true);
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

        var otherReleaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        var subject = releaseSubject.Subject;

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithOrder(1)
            .WithFilters([subject.Filters[0]])
            .WithFilterGroups([subject.Filters[1].FilterGroups[0]])
            .WithFilterItems([subject.Filters[2].FilterGroups[0].FilterItems[0]])
            .WithIndicators([subject.IndicatorGroups[0].Indicators[0]])
            .WithSubjects([otherReleaseSubject.Subject])
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.AddRange(releaseSubject, otherReleaseSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            AddDataFiles(
                contentDbContext,
                releaseVersion.Id,
                [releaseSubject.Subject, otherReleaseSubject.Subject],
                attachToReleaseVersion: true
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
                subjectIds: SetOf(otherReleaseSubject.Subject.Id)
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
            Assert.Equal(otherReleaseSubject.Subject.Id, savedSubjectFootnote.SubjectId);
            Assert.Equal(footnote.Id, savedSubjectFootnote.FootnoteId);

            Assert.Empty(statisticsDbContext.FilterFootnote);
            Assert.Empty(statisticsDbContext.FilterGroupFootnote);
            Assert.Empty(statisticsDbContext.FilterItemFootnote);
            Assert.Empty(statisticsDbContext.IndicatorFootnote);
        }
    }

    [Fact]
    public async Task UpdateFootnote_FootnoteHasFloatingLinks_RemovesFloatingLinks()
    {
        var releaseVersion = _fixture.DefaultStatsReleaseVersion().Generate();

        var releaseSubject = _fixture
            .DefaultReleaseSubject()
            .WithReleaseVersion(releaseVersion)
            .WithSubject(_fixture.DefaultSubject())
            .Generate();

        var removedSubject = _fixture
            .DefaultSubject()
            .WithFilters(_fixture.DefaultFilter(filterGroupCount: 1, filterItemCount: 1).Generate(3))
            .WithIndicatorGroups(
                _fixture.DefaultIndicatorGroup().WithIndicators(_fixture.DefaultIndicator().Generate(1)).Generate(1)
            )
            .Generate();

        var footnote = _fixture
            .DefaultFootnote()
            .WithReleaseVersion(releaseVersion)
            .WithOrder(1)
            .WithFilters([removedSubject.Filters[0]])
            .WithFilterGroups([removedSubject.Filters[1].FilterGroups[0]])
            .WithFilterItems([removedSubject.Filters[2].FilterGroups[0].FilterItems[0]])
            .WithIndicators([removedSubject.IndicatorGroups[0].Indicators[0]])
            .WithSubjects([releaseSubject.Subject, removedSubject])
            .Generate();

        var contextId = Guid.NewGuid().ToString();

        await using (var contentDbContext = InMemoryApplicationDbContext(contextId))
        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            statisticsDbContext.ReleaseVersion.Add(releaseVersion);
            statisticsDbContext.ReleaseSubject.Add(releaseSubject);
            statisticsDbContext.Subject.Add(removedSubject);
            statisticsDbContext.Footnote.Add(footnote);
            await statisticsDbContext.SaveChangesAsync();

            contentDbContext.Add(
                _fixture
                    .DefaultReleaseVersion()
                    .WithId(releaseVersion.Id)
                    .WithRelease(_fixture.DefaultRelease())
                    .Generate()
            );
            AddDataFiles(contentDbContext, releaseVersion.Id, [releaseSubject.Subject], attachToReleaseVersion: true);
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
                subjectIds: SetOf(releaseSubject.Subject.Id)
            );

            result.AssertRight();
        }

        VerifyAllMocks(dataBlockService);

        await using (var statisticsDbContext = InMemoryStatisticsDbContext(contextId))
        {
            var savedSubjectFootnote = Assert.Single(statisticsDbContext.SubjectFootnote);
            Assert.Equal(releaseSubject.Subject.Id, savedSubjectFootnote.SubjectId);
            Assert.Equal(footnote.Id, savedSubjectFootnote.FootnoteId);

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
            AddDataFiles(contentDbContext, releaseVersion.Id, [subject], attachToReleaseVersion: true);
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
            AddDataFiles(
                contentDbContext,
                releaseVersion.Id,
                [subject, otherSubject1, otherSubject2],
                attachToReleaseVersion: true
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
    public async Task ReorderFootnotes()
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
            var request = new FootnotesReorderRequest
            {
                FootnoteIds = ListOf(footnotes[2].Id, footnotes[0].Id, footnotes[1].Id),
            };

            var result = await service.ReorderFootnotes(releaseVersion.Id, request);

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
    public async Task ReorderFootnotes_ReleaseNotFound()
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
            var result = await service.ReorderFootnotes(
                Guid.NewGuid(),
                new FootnotesReorderRequest { FootnoteIds = ListOf(footnotes[0].Id, footnotes[1].Id) }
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
    public async Task ReorderFootnotes_FootnoteMissing()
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
            var request = new FootnotesReorderRequest { FootnoteIds = ListOf(footnotes[1].Id) };

            var result = await service.ReorderFootnotes(releaseVersion.Id, request);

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
    public async Task ReorderFootnotes_FootnoteNotForRelease()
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
            var request = new FootnotesReorderRequest
            {
                FootnoteIds = ListOf(footnotes[1].Id, footnotes[0].Id, Guid.NewGuid()),
            };

            var result = await service.ReorderFootnotes(releaseVersion.Id, request);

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
        IReadOnlyList<Footnote>? footnotes = null,
        DataImportStatus importStatus = DataImportStatus.COMPLETE,
        Guid? replacingId = null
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
                var releaseVersionSubjectIds = (releaseSubjects ?? [])
                    .Where(releaseSubject => releaseSubject.ReleaseVersionId == releaseVersion.Id)
                    .Select(releaseSubject => releaseSubject.SubjectId)
                    .ToHashSet();

                AddDataFiles(
                    contentDbContext,
                    releaseVersion.Id,
                    subjects!.Where(subject => !releaseVersionSubjectIds.Contains(subject.Id))
                );
                AddDataFiles(
                    contentDbContext,
                    releaseVersion.Id,
                    subjects!.Where(subject => releaseVersionSubjectIds.Contains(subject.Id)),
                    attachToReleaseVersion: true,
                    importStatus: importStatus,
                    replacingId: replacingId
                );
            }

            await contentDbContext.SaveChangesAsync();
        }
    }

    private void AddDataFiles(
        ContentDbContext contentDbContext,
        Guid releaseVersionId,
        IEnumerable<Subject> subjects,
        bool attachToReleaseVersion = false,
        DataImportStatus importStatus = DataImportStatus.COMPLETE,
        Guid? replacingId = null
    )
    {
        foreach (var subject in subjects)
        {
            var file = new File
            {
                Id = Guid.NewGuid(),
                RootPath = Guid.NewGuid(),
                Filename = "data.csv",
                Type = FileType.Data,
                SubjectId = subject.Id,
                DataStorageVersion = DataStorageVersion.StatsDB,
                ReplacingId = replacingId,
            };

            contentDbContext.Files.Add(file);

            if (attachToReleaseVersion)
            {
                contentDbContext.ReleaseFiles.Add(
                    _fixture.DefaultReleaseFile().WithReleaseVersionId(releaseVersionId).WithFile(file).Generate()
                );
                contentDbContext.DataImports.Add(
                    _fixture.DefaultDataImport().WithFile(file).WithStatus(importStatus).Generate()
                );
            }
        }
    }

    private static async Task<Either<ActionResult, Footnote>> CreateFootnoteWithConfiguration(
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

    private static async Task<Either<ActionResult, Footnote>> UpdateFootnoteWithConfiguration(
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
        IStorageDataSetResolver? storageDataSetResolver = null,
        IRolloverReviewService? rolloverReviewService = null
    )
    {
        var contentContext = contentDbContext ?? new Mock<ContentDbContext>().Object;

        var footnoteRepository = new FootnoteRepository(statisticsDbContext, Mock.Of<ILogger<FootnoteRepository>>());

        return new FootnoteService(
            statisticsDbContext,
            contentContext,
            contentPersistenceHelper ?? new PersistenceHelper<ContentDbContext>(contentContext),
            userService ?? AlwaysTrueUserService().Object,
            dataBlockService ?? Mock.Of<IDataBlockService>(Strict),
            footnoteRepository,
            storageDataSetResolver ?? BuildStorageDataSetResolver(contentContext, statisticsDbContext),
            rolloverReviewService
                ?? (
                    contentDbContext is null
                        ? Mock.Of<IRolloverReviewService>()
                        : new RolloverReviewService(contentDbContext)
                )
        );
    }
}
