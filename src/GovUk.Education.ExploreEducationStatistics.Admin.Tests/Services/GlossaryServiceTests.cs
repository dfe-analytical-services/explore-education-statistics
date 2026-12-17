#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Utils.ContentDbUtils;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public class GlossaryServiceTests
{
    [Fact]
    public async Task GetGlossary()
    {
        var entries = new List<GlossaryEntry>
        {
            new()
            {
                Title = "Exclusions",
                Slug = "exclusions-slug",
                Body = "Exclusions body",
            },
            new()
            {
                Title = "Absence",
                Slug = "absence-slug",
                Body = "Absence body",
            },
        };

        var contextId = Guid.NewGuid().ToString();
        await using (var context = InMemoryContentDbContext(contextId))
        {
            await context.GlossaryEntries.AddRangeAsync(entries);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var glossaryService = BuildService(contentDbContext: context);

            var result = await glossaryService.GetGlossary();

            Assert.Equal(26, result.Count);

            var categoryA = result[0];
            Assert.Single(categoryA.Entries);

            AssertGlossaryEntry(entries[1], categoryA.Entries[0]);

            var categoryE = result[4];
            Assert.Single(categoryE.Entries);

            AssertGlossaryEntry(entries[0], categoryE.Entries[0]);
        }
    }

    [Fact]
    public async Task GetGlossary_NoEntries()
    {
        var glossaryService = BuildService();

        var result = await glossaryService.GetGlossary();

        Assert.All(result, category => Assert.Empty(category.Entries));
    }

    [Fact]
    public async Task GetGlossary_OnlyReturnsTenantEntries()
    {
        var eesEntry = new GlossaryEntry
        {
            Title = "Absence",
            Slug = "absence-slug",
            Body = "EES absence body",
            Tenant = "ees",
        };
        var egsEntry = new GlossaryEntry
        {
            Title = "Attendance",
            Slug = "attendance-slug",
            Body = "EGS attendance body",
            Tenant = "egs",
        };

        var contextId = Guid.NewGuid().ToString();
        await using (var context = InMemoryContentDbContext(contextId))
        {
            await context.GlossaryEntries.AddRangeAsync(eesEntry, egsEntry);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var glossaryService = BuildService(contentDbContext: context, tenantKey: "egs");

            var result = await glossaryService.GetGlossary();

            var entry = Assert.Single(result.SelectMany(category => category.Entries));
            AssertGlossaryEntry(egsEntry, entry);
        }
    }

    [Fact]
    public async Task GetGlossaryEntry()
    {
        var entry = new GlossaryEntry
        {
            Title = "Exclusions",
            Slug = "exclusions-slug",
            Body = "Exclusions body",
        };

        var contextId = Guid.NewGuid().ToString();
        await using (var context = InMemoryContentDbContext(contextId))
        {
            await context.GlossaryEntries.AddRangeAsync(entry);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var glossaryService = BuildService(contentDbContext: context);

            var result = await glossaryService.GetGlossaryEntry("exclusions-slug");

            var viewModel = result.AssertRight();

            AssertGlossaryEntry(entry, viewModel);
        }
    }

    [Fact]
    public async Task GetGlossaryEntry_SameSlugInEachTenant_ReturnsTenantEntry()
    {
        var eesEntry = new GlossaryEntry
        {
            Title = "Absence",
            Slug = "absence-slug",
            Body = "EES absence body",
            Tenant = "ees",
        };
        var egsEntry = new GlossaryEntry
        {
            Title = "Absence",
            Slug = "absence-slug",
            Body = "EGS absence body",
            Tenant = "egs",
        };

        var contextId = Guid.NewGuid().ToString();
        await using (var context = InMemoryContentDbContext(contextId))
        {
            await context.GlossaryEntries.AddRangeAsync(eesEntry, egsEntry);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var glossaryService = BuildService(contentDbContext: context, tenantKey: "egs");

            var result = await glossaryService.GetGlossaryEntry("absence-slug");

            AssertGlossaryEntry(egsEntry, result.AssertRight());
        }
    }

    [Fact]
    public async Task GetGlossaryEntry_OtherTenant_ReturnsNotFound()
    {
        var entry = new GlossaryEntry
        {
            Title = "Absence",
            Slug = "absence-slug",
            Body = "EES absence body",
            Tenant = "ees",
        };

        var contextId = Guid.NewGuid().ToString();
        await using (var context = InMemoryContentDbContext(contextId))
        {
            await context.GlossaryEntries.AddAsync(entry);
            await context.SaveChangesAsync();
        }

        await using (var context = InMemoryContentDbContext(contextId))
        {
            var glossaryService = BuildService(contentDbContext: context, tenantKey: "egs");

            var result = await glossaryService.GetGlossaryEntry("absence-slug");

            result.AssertNotFound();
        }
    }

    [Fact]
    public async Task GetGlossaryEntry_NotFound()
    {
        var glossaryService = BuildService();

        var result = await glossaryService.GetGlossaryEntry("absence-slug");

        result.AssertNotFound();
    }

    private static void AssertGlossaryEntry(GlossaryEntry glossaryEntry, GlossaryEntryViewModel viewModel)
    {
        Assert.Equal(glossaryEntry.Title, viewModel.Title);
        Assert.Equal(glossaryEntry.Slug, viewModel.Slug);
        Assert.Equal(glossaryEntry.Body, viewModel.Body);
    }

    private static GlossaryService BuildService(
        ContentDbContext? contentDbContext = null,
        string tenantKey = TenantOptions.DefaultKey
    )
    {
        return new GlossaryService(
            contentDbContext ?? InMemoryContentDbContext(),
            new TenantOptions { Key = tenantKey }.ToOptionsWrapper()
        );
    }
}
