#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using Microsoft.EntityFrameworkCore;
using static GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.DbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public abstract class RolloverReviewServiceTests
{
    private static readonly Guid ReleaseVersionId = Guid.NewGuid();

    public class FlagForReviewTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task CreatesRowThatNeedsReview()
        {
            var contextId = Guid.NewGuid().ToString();
            var itemId = Guid.NewGuid();
            var sourceItemId = Guid.NewGuid();

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .FlagForReview(ReleaseVersionId, RolloverReviewItemType.DataBlock, itemId, sourceItemId);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var item = await context.RolloverReviewItems.SingleAsync();
                Assert.Equal(ReleaseVersionId, item.ReleaseVersionId);
                Assert.Equal(RolloverReviewItemType.DataBlock, item.ItemType);
                Assert.Equal(itemId, item.ItemId);
                Assert.Equal(sourceItemId, item.SourceItemId);
                Assert.Equal(RolloverReviewStatus.NeedsReview, item.Status);
            }
        }

        [Fact]
        public async Task GivenAlreadyFlagged_LeavesExistingRowUnchanged()
        {
            var contextId = Guid.NewGuid().ToString();
            var existing = Item(RolloverReviewItemType.Footnote, RolloverReviewStatus.ValidatedWithChanges);

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.Add(existing);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .FlagForReview(ReleaseVersionId, existing.ItemType, existing.ItemId, sourceItemId: Guid.NewGuid());
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var item = await context.RolloverReviewItems.SingleAsync();
                Assert.Equal(existing.Id, item.Id);
                Assert.Equal(existing.SourceItemId, item.SourceItemId);
                Assert.Equal(RolloverReviewStatus.ValidatedWithChanges, item.Status);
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

    public class RemoveReviewItemTests : RolloverReviewServiceTests
    {
        [Fact]
        public async Task DeletesOnlyThatRow()
        {
            var contextId = Guid.NewGuid().ToString();
            var toRemove = Item(RolloverReviewItemType.DataBlock, RolloverReviewStatus.ValidatedUnchanged);
            var sameItemIdOtherType = Item(RolloverReviewItemType.Footnote, itemId: toRemove.ItemId);
            var sameItemIdOtherReleaseVersion = Item(
                RolloverReviewItemType.DataBlock,
                itemId: toRemove.ItemId,
                releaseVersionId: Guid.NewGuid()
            );

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                context.RolloverReviewItems.AddRange(toRemove, sameItemIdOtherType, sameItemIdOtherReleaseVersion);
                await context.SaveChangesAsync();
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                await BuildService(context)
                    .RemoveReviewItem(ReleaseVersionId, RolloverReviewItemType.DataBlock, toRemove.ItemId);
            }

            await using (var context = InMemoryApplicationDbContext(contextId))
            {
                var remainingIds = await context.RolloverReviewItems.Select(item => item.Id).ToListAsync();
                Assert.Equal(
                    new[] { sameItemIdOtherType.Id, sameItemIdOtherReleaseVersion.Id }.Order(),
                    remainingIds.Order()
                );
            }
        }

        [Fact]
        public async Task GivenNoRow_DoesNothing()
        {
            await using var context = InMemoryApplicationDbContext();

            await BuildService(context)
                .RemoveReviewItem(ReleaseVersionId, RolloverReviewItemType.DataFile, Guid.NewGuid());

            Assert.Empty(context.RolloverReviewItems);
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
        public async Task NotGraduated_IncludesEveryStatus()
        {
            await using var context = await SeedContext();
            var service = BuildService(context);

            var items = await service.ListNotGraduated(ReleaseVersionId, RolloverReviewItemType.DataFile);

            Assert.Equal(
                new[] { _needsReviewDataFile.Id, _mappingConfirmedDataFile.Id }.Order(),
                items.Select(item => item.Id).Order()
            );
            Assert.Equal(2, await service.CountNotGraduated(ReleaseVersionId, RolloverReviewItemType.DataFile));
        }

        [Fact]
        public async Task NeedingReview_IncludesOnlyNeedsReviewItems()
        {
            await using var context = await SeedContext();
            var service = BuildService(context);

            var items = await service.ListNeedingReview(ReleaseVersionId, RolloverReviewItemType.DataFile);

            Assert.Equal(_needsReviewDataFile.Id, Assert.Single(items).Id);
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
            Created = DateTime.UtcNow,
        };

    private static RolloverReviewService BuildService(ContentDbContext context) => new(context);
}
