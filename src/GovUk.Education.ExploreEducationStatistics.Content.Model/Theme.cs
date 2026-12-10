using System.ComponentModel.DataAnnotations;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model;

public class Theme
{
    [Key]
    [Required]
    public Guid Id { get; set; }

    public string Slug { get; set; }

    [Required]
    public string Title { get; set; }

    public string Summary { get; set; }

    public List<Publication> Publications { get; set; }

    /// <summary>
    /// The key of the tenant (brand) the theme belongs to, e.g. "ees" or "egs". New themes should normally use
    /// the environment's <see cref="TenantOptions.Key"/>.
    /// </summary>
    public string Tenant { get; set; } = TenantOptions.DefaultKey;

    public bool IsTestOrSeedTheme() => Title.StartsWith("UI test theme") || Title.StartsWith("Seed theme");

    internal class Config : IEntityTypeConfiguration<Theme>
    {
        public void Configure(EntityTypeBuilder<Theme> builder)
        {
            builder.Property(t => t.Tenant).HasMaxLength(20).IsRequired().HasDefaultValue(TenantOptions.DefaultKey);
        }
    }
}
