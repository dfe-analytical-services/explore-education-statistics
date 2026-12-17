#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public abstract class RolloverReviewServiceTests
{
    private static readonly Guid ReleaseVersionId = Guid.NewGuid();

    public class CreateReviewItemsIfNotExistTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task CreatesARowThatNeedsReviewForEachItem()
        {
            var contextId = Guid.NewGuid().ToString();
            var itemWithSource = new ItemIdAndSourceId(ItemId: Guid.NewGuid(), SourceItemId: Guid.NewGuid());
            var itemWithoutSource = new ItemIdAndSourceId(ItemId: Guid.NewGuid());

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .CreateReviewItemsIfNotExist(
                        ReleaseVersionId,
                        RolloverReviewItemType.DataBlock,
                        [itemWithSource, itemWithoutSource]
                    );
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var reviewItems = await context.RolloverReviewItems.ToListAsync();
                Assert.Equal(2, reviewItems.Count);
                Assert.All(reviewItems, reviewItem =>
                {
                    Assert.Equal(ReleaseVersionId, reviewItem.ReleaseVersionId);
                    Assert.Equal(RolloverReviewItemType.DataBlock, reviewItem.ItemType);
                    Assert.Equal(RolloverReviewStatus.NeedsReview, reviewItem.Status);
                    Assert.NotEqual(default, reviewItem.Created);
                });
                Assert.Equal(
                    itemWithSource.SourceItemId,
                    Assert.Single(reviewItems, reviewItem => reviewItem.ItemId == itemWithSource.ItemId).SourceItemId
                );
                Assert.Null(
                    Assert.Single(reviewItems, reviewItem => reviewItem.ItemId == itemWithoutSource.ItemId).SourceItemId
                );
            }
        }

        [Fact]
        public async Task GivenAnItemThatAlreadyHasARow_LeavesThatRowUnchanged()
        {
            var contextId = Guid.NewGuid().ToString();
            var existing = Item(RolloverReviewItemType.Footnote, RolloverReviewStatus.ValidatedWithChanges);
            var newItem = new ItemIdAndSourceId(ItemId: Guid.NewGuid());

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.Add(existing);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .CreateReviewItemsIfNotExist(
                        ReleaseVersionId,
                        existing.ItemType,
                        [new ItemIdAndSourceId(existing.ItemId, SourceItemId: Guid.NewGuid()), newItem]
                    );
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var reviewItems = await context.RolloverReviewItems.ToListAsync();
                Assert.Equal(2, reviewItems.Count);

                var existingReviewItem = Assert.Single(reviewItems, reviewItem => reviewItem.Id == existing.Id);
                Assert.Equal(existing.SourceItemId, existingReviewItem.SourceItemId);
                Assert.Equal(RolloverReviewStatus.ValidatedWithChanges, existingReviewItem.Status);

                Assert.Single(reviewItems, reviewItem => reviewItem.ItemId == newItem.ItemId);
            }
        }
    }

    public class ConfirmMappingTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task SetsMappingConfirmedAndKeepsRow()
        {
            var contextId = Guid.NewGuid().ToString();
            var existing = Item(RolloverReviewItemType.DataFile);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.Add(existing);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context).ConfirmMapping(ReleaseVersionId, existing.ItemId);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var item = await context.RolloverReviewItems.SingleAsync();
                Assert.Equal(RolloverReviewStatus.MappingConfirmed, item.Status);
            }
        }

        [Fact]
        public async Task GivenNoDataFileRow_Throws()
        {
            await using var context = InMemoryApplicationDbContext();

            // A data block row with the same id isn't a data file row.
            var dataBlockRow = Item(RolloverReviewItemType.DataBlock);
            context.RolloverReviewItems.Add(dataBlockRow);
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                BuildService(context).ConfirmMapping(ReleaseVersionId, dataBlockRow.ItemId)
            );
        }
    }

    public class RecordValidationTests : RolloverReviewServiceTests
    {
        [Theory]
        [InlineData(RolloverReviewItemType.DataBlock, false, RolloverReviewStatus.ValidatedUnchanged)]
        [InlineData(RolloverReviewItemType.DataBlock, true, RolloverReviewStatus.ValidatedWithChanges)]
        [InlineData(RolloverReviewItemType.Footnote, false, RolloverReviewStatus.ValidatedUnchanged)]
        [InlineData(RolloverReviewItemType.Footnote, true, RolloverReviewStatus.ValidatedWithChanges)]
        public async Task SetsValidatedStatusAndKeepsRow(
            RolloverReviewItemType itemType,
            bool hasChanges,
            RolloverReviewStatus expectedStatus
        )
        {
            var contextId = Guid.NewGuid().ToString();
            var existing = Item(itemType);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.Add(existing);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context).RecordValidation(ReleaseVersionId, itemType, existing.ItemId, hasChanges);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var item = await context.RolloverReviewItems.SingleAsync();
                Assert.Equal(expectedStatus, item.Status);
            }
        }

        [Theory]
        [InlineData(RolloverReviewItemType.DataFile)]
        [InlineData(RolloverReviewItemType.RelatedInformation)]
        [InlineData(RolloverReviewItemType.DataGuidance)]
        [InlineData(RolloverReviewItemType.SupportingFile)]
        public async Task GivenItemTypeThatIsNotValidated_Throws(RolloverReviewItemType itemType)
        {
            await using var context = InMemoryApplicationDbContext();
            var existing = Item(itemType);
            context.RolloverReviewItems.Add(existing);
            await context.SaveChangesAsync();

            await Assert.ThrowsAsync<ArgumentException>(() =>
                BuildService(context).RecordValidation(ReleaseVersionId, itemType, existing.ItemId, hasChanges: false)
            );
        }

        [Fact]
        public async Task GivenNoRow_Throws()
        {
            await using var context = InMemoryApplicationDbContext();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                BuildService(context)
                    .RecordValidation(
                        ReleaseVersionId,
                        RolloverReviewItemType.DataBlock,
                        Guid.NewGuid(),
                        hasChanges: false
                    )
            );
        }
    }

    public class ResetToNeedsReviewTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task SetsNeedsReview()
        {
            var contextId = Guid.NewGuid().ToString();
            var existing = Item(RolloverReviewItemType.DataFile, RolloverReviewStatus.MappingConfirmed);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.Add(existing);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context).ResetToNeedsReview(ReleaseVersionId, existing.ItemType, existing.ItemId);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var item = await context.RolloverReviewItems.SingleAsync();
                Assert.Equal(RolloverReviewStatus.NeedsReview, item.Status);
            }
        }

        [Fact]
        public async Task GivenNoRow_Throws()
        {
            await using var context = InMemoryApplicationDbContext();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                BuildService(context)
                    .ResetToNeedsReview(ReleaseVersionId, RolloverReviewItemType.Footnote, Guid.NewGuid())
            );
        }
    }

    public class RemoveReviewItemsTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task DeletesOnlyThoseRows()
        {
            var contextId = Guid.NewGuid().ToString();
            var toRemove1 = Item(RolloverReviewItemType.DataBlock, RolloverReviewStatus.ValidatedUnchanged);
            var toRemove2 = Item(RolloverReviewItemType.DataBlock);
            var notListed = Item(RolloverReviewItemType.DataBlock);
            var sameItemIdOtherType = Item(RolloverReviewItemType.Footnote, itemId: toRemove1.ItemId);
            var sameItemIdOtherReleaseVersion = Item(
                RolloverReviewItemType.DataBlock,
                itemId: toRemove1.ItemId,
                releaseVersionId: Guid.NewGuid()
            );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.AddRange(
                    toRemove1,
                    toRemove2,
                    notListed,
                    sameItemIdOtherType,
                    sameItemIdOtherReleaseVersion
                );
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .RemoveReviewItems(
                        ReleaseVersionId,
                        RolloverReviewItemType.DataBlock,
                        [toRemove1.ItemId, toRemove2.ItemId]
                    );
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var remainingIds = await context.RolloverReviewItems.Select(item => item.Id).ToListAsync();
                Assert.Equal(
                    new[] { notListed.Id, sameItemIdOtherType.Id, sameItemIdOtherReleaseVersion.Id }.Order(),
                    remainingIds.Order()
                );
            }
        }

        [Fact]
        public async Task GivenItemsWithoutRows_DoesNothing()
        {
            await using var context = InMemoryApplicationDbContext();

            await BuildService(context)
                .RemoveReviewItems(ReleaseVersionId, RolloverReviewItemType.DataFile, [Guid.NewGuid()]);

            Assert.Empty(context.RolloverReviewItems);
        }
    }

    public class FindTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task ReturnsTheItemsRowWhateverItsStatus()
        {
            var contextId = Guid.NewGuid().ToString();
            var dataFile = Item(RolloverReviewItemType.DataFile, RolloverReviewStatus.MappingConfirmed);
            var sameItemIdOtherType = Item(RolloverReviewItemType.Footnote, itemId: dataFile.ItemId);
            var sameItemIdOtherReleaseVersion = Item(
                RolloverReviewItemType.DataFile,
                itemId: dataFile.ItemId,
                releaseVersionId: Guid.NewGuid()
            );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.AddRange(dataFile, sameItemIdOtherType, sameItemIdOtherReleaseVersion);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var found = await BuildService(context)
                    .Find(ReleaseVersionId, RolloverReviewItemType.DataFile, dataFile.ItemId);

                Assert.Equal(dataFile.Id, found?.Id);
            }
        }

        [Fact]
        public async Task GivenNoRow_ReturnsNull()
        {
            await using var context = InMemoryApplicationDbContext();

            var found = await BuildService(context)
                .Find(ReleaseVersionId, RolloverReviewItemType.DataFile, Guid.NewGuid());

            Assert.Null(found);
        }
    }

    public class ListAndCountTests : RolloverReviewServiceTests
    {
        private readonly RolloverReviewItem _needsReviewDataFile = Item(RolloverReviewItemType.DataFile);

        private readonly RolloverReviewItem _mappingConfirmedDataFile = Item(
            RolloverReviewItemType.DataFile,
            RolloverReviewStatus.MappingConfirmed
        );

        private readonly RolloverReviewItem _otherTypeItem = Item(RolloverReviewItemType.DataBlock);

        private readonly RolloverReviewItem _otherReleaseVersionItem = Item(
            RolloverReviewItemType.DataFile,
            releaseVersionId: Guid.NewGuid()
        );

        [Fact]
        public async Task ListAndCount_IncludeEveryStatus()
        {
            await using var context = await SeedContext();
            var service = BuildService(context);

            var items = await service.List(ReleaseVersionId, RolloverReviewItemType.DataFile);

            Assert.Equal(
                new[] { _needsReviewDataFile.Id, _mappingConfirmedDataFile.Id }.Order(),
                items.Select(item => item.Id).Order()
            );
            Assert.Equal(2, await service.Count(ReleaseVersionId, RolloverReviewItemType.DataFile));
        }

        [Fact]
        public async Task CountNeedingReview_IncludesOnlyNeedsReviewItems()
        {
            await using var context = await SeedContext();
            var service = BuildService(context);

            Assert.Equal(1, await service.CountNeedingReview(ReleaseVersionId, RolloverReviewItemType.DataFile));
        }

        private async Task<ContentDbContext> SeedContext()
        {
            var context = InMemoryApplicationDbContext();
            context.RolloverReviewItems.AddRange(
                _needsReviewDataFile,
                _mappingConfirmedDataFile,
                _otherTypeItem,
                _otherReleaseVersionItem
            );
            await context.SaveChangesAsync();
            return context;
        }
    }

    private static RolloverReviewItem Item(
        RolloverReviewItemType itemType,
        RolloverReviewStatus status = RolloverReviewStatus.NeedsReview,
        Guid? itemId = null,
        Guid? releaseVersionId = null
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReleaseVersionId = releaseVersionId ?? ReleaseVersionId,
            ItemType = itemType,
            ItemId = itemId ?? Guid.NewGuid(),
            SourceItemId = Guid.NewGuid(),
            Status = status,
        };

    private static RolloverReviewService BuildService(ContentDbContext context) => new(context);
}
