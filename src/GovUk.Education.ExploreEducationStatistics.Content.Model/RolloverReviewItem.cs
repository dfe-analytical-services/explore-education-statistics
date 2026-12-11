#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model;

/// <summary>
/// An item copied into a rollover release from its template release that hasn't graduated yet.
/// </summary>
/// <remarks>
/// <para>
/// The row is created when the item is copied and deleted when the item graduates (or is deleted). A data file
/// graduates when it's kept unchanged or its replacement is swapped in, and its data blocks and footnotes graduate
/// with it. Every other type graduates when it's confirmed.
/// </para>
/// <para>
/// <see cref="Status"/> is the last thing a person did to the item. Which values apply depends on
/// <see cref="ItemType"/>:
/// </para>
/// <list type="table">
/// <listheader><term>Status</term><description>Applies to</description></listheader>
/// <item><term>NeedsReview</term><description>Every type. The starting status.</description></item>
/// <item><term>MappingConfirmed</term><description>DataFile only.</description></item>
/// <item><term>ValidatedUnchanged, ValidatedWithChanges</term><description>DataBlock and Footnote only.</description></item>
/// </list>
/// <para>
/// Set <see cref="Status"/> only through <c>RolloverReviewService</c>'s typed methods, which stop a status being
/// given to an item type it doesn't apply to.
/// </para>
/// </remarks>
public class RolloverReviewItem : ICreatedTimestamp<DateTimeOffset>
{
    public Guid Id { get; set; }

    public Guid ReleaseVersionId { get; set; }

    public ReleaseVersion ReleaseVersion { get; set; } = null!;

    public RolloverReviewItemType ItemType { get; set; }

    // Not a foreign key: a File, DataBlockVersion or (Statistics DB) Footnote id, depending on ItemType.
    public Guid ItemId { get; set; }

    // The template item this was copied from. Only DataBlock and Footnote rows have one: a rolled-over data file
    // shares its File with the template, so ItemId already identifies both.
    public Guid? SourceItemId { get; set; }

    public RolloverReviewStatus Status { get; set; } = RolloverReviewStatus.NeedsReview;

    public DateTimeOffset Created { get; set; }

    internal class Config : IEntityTypeConfiguration<RolloverReviewItem>
    {
        public void Configure(EntityTypeBuilder<RolloverReviewItem> builder)
        {
            builder
                .HasOne(item => item.ReleaseVersion)
                .WithMany()
                .HasForeignKey(item => item.ReleaseVersionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .Property(item => item.ItemType)
                .HasConversion(new EnumToStringConverter<RolloverReviewItemType>())
                .HasMaxLength(25);

            builder
                .Property(item => item.Status)
                .HasConversion(new EnumToStringConverter<RolloverReviewStatus>())
                .HasMaxLength(25);

            builder
                .HasIndex(item => new
                {
                    item.ReleaseVersionId,
                    item.ItemType,
                    item.ItemId,
                })
                .IsUnique();
        }
    }
}

public enum RolloverReviewItemType
{
    DataFile,
    DataBlock,
    Footnote,
    RelatedInformation,
    DataGuidance,
    SupportingFile,
}

/// <summary>The last thing a person did to a <see cref="RolloverReviewItem"/>.</summary>
public enum RolloverReviewStatus
{
    /// <summary>Nothing yet.</summary>
    NeedsReview,

    /// <summary>
    /// DataFile only: the replacement's mapping has been confirmed. The swap waits until the file's data blocks and
    /// footnotes have been validated.
    /// </summary>
    MappingConfirmed,

    /// <summary>DataBlock and Footnote only: validated against the new data, with no edits.</summary>
    ValidatedUnchanged,

    /// <summary>DataBlock and Footnote only: validated against the new data, with edits.</summary>
    ValidatedWithChanges,
}
