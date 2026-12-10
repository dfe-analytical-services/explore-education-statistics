using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Cache;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static Moq.MockBehavior;
using static Newtonsoft.Json.JsonConvert;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Tests.Cache;

public class GlossaryCacheServiceTests
{
    private readonly List<GlossaryCategoryViewModel> _glossary =
    [
        new(Heading: 'A', Entries: [new GlossaryEntryViewModel(Title: "A title", Slug: "A slug", Body: "A body")]),
    ];

    [Fact]
    public async Task GetGlossary_NoCachedGlossary()
    {
        var cacheKey = new GlossaryCacheKey();

        var publicBlobCacheService = new Mock<IPublicBlobCacheService>(Strict);

        publicBlobCacheService
            .Setup(s => s.GetItemAsync(cacheKey, typeof(List<GlossaryCategoryViewModel>)))
            .ReturnsAsync((object?)null);

        publicBlobCacheService.Setup(s => s.SetItemAsync<object>(cacheKey, _glossary)).Returns(Task.CompletedTask);

        var glossaryService = new Mock<IGlossaryService>(Strict);

        glossaryService.Setup(s => s.GetGlossary()).ReturnsAsync(_glossary);

        var service = BuildService(
            glossaryService: glossaryService.Object,
            publicBlobCacheService: publicBlobCacheService.Object
        );

        var result = await service.GetGlossary();

        VerifyAllMocks(glossaryService, publicBlobCacheService);

        result.AssertDeepEqualTo(_glossary);
    }

    [Fact]
    public async Task GetGlossary_CachedGlossary()
    {
        var publicBlobCacheService = new Mock<IPublicBlobCacheService>(Strict);

        publicBlobCacheService
            .Setup(s => s.GetItemAsync(new GlossaryCacheKey(), typeof(List<GlossaryCategoryViewModel>)))
            .ReturnsAsync(_glossary);

        var service = BuildService(publicBlobCacheService: publicBlobCacheService.Object);

        var result = await service.GetGlossary();

        VerifyAllMocks(publicBlobCacheService);

        result.AssertDeepEqualTo(_glossary);
    }

    [Theory]
    [InlineData("ees")]
    [InlineData("egs")]
    public async Task GetGlossary_OnlyReturnsEntriesOfConfiguredTenant_TreatingNullTenantAsEes(string tenant)
    {
        List<GlossaryCategoryViewModel> glossary =
        [
            new(
                Heading: 'A',
                Entries:
                [
                    new GlossaryEntryViewModel(Title: "A EES", Slug: "a-ees", Body: "") { Tenant = "ees" },
                    new GlossaryEntryViewModel(Title: "A EGS", Slug: "a-egs", Body: "") { Tenant = "egs" },
                    new GlossaryEntryViewModel(Title: "A null tenant", Slug: "a-null-tenant", Body: ""),
                ]
            ),
            new(
                Heading: 'B',
                Entries: [new GlossaryEntryViewModel(Title: "B EGS", Slug: "b-egs", Body: "") { Tenant = "egs" }]
            ),
        ];

        var publicBlobCacheService = new Mock<IPublicBlobCacheService>(Strict);

        publicBlobCacheService
            .Setup(s => s.GetItemAsync(new GlossaryCacheKey(), typeof(List<GlossaryCategoryViewModel>)))
            .ReturnsAsync(glossary);

        var service = BuildService(publicBlobCacheService: publicBlobCacheService.Object, tenant: tenant);

        var result = await service.GetGlossary();

        VerifyAllMocks(publicBlobCacheService);

        // Categories left with no entries are kept, as the glossary page shows every letter.
        Assert.Equal(['A', 'B'], result.Select(category => category.Heading));

        string[] expectedCategoryASlugs = tenant == "ees" ? ["a-ees", "a-null-tenant"] : ["a-egs"];
        string[] expectedCategoryBSlugs = tenant == "ees" ? [] : ["b-egs"];
        Assert.Equal(expectedCategoryASlugs, result[0].Entries.Select(entry => entry.Slug));
        Assert.Equal(expectedCategoryBSlugs, result[1].Entries.Select(entry => entry.Slug));
    }

    [Fact]
    public async Task UpdateGlossary()
    {
        var glossaryService = new Mock<IGlossaryService>(Strict);

        glossaryService.Setup(s => s.GetGlossary()).ReturnsAsync(_glossary);

        var publicBlobCacheService = new Mock<IPublicBlobCacheService>(Strict);

        publicBlobCacheService
            .Setup(s => s.SetItemAsync<object>(new GlossaryCacheKey(), _glossary))
            .Returns(Task.CompletedTask);

        var service = BuildService(
            glossaryService: glossaryService.Object,
            publicBlobCacheService: publicBlobCacheService.Object
        );

        var result = await service.UpdateGlossary();

        // There should be no attempt on the cache service to get the cached resource

        VerifyAllMocks(glossaryService, publicBlobCacheService);

        Assert.Equal(_glossary, result);
    }

    [Fact]
    public void GlossaryCategoryViewModel_SerializeAndDeserialize()
    {
        var original = new GlossaryCategoryViewModel(
            Heading: 'A',
            Entries: new List<GlossaryEntryViewModel> { new(Body: "A body", Slug: "A slug", Title: "A title") }
        );

        var converted = DeserializeObject<GlossaryCategoryViewModel>(SerializeObject(original));
        converted.AssertDeepEqualTo(original);
    }

    private static GlossaryCacheService BuildService(
        IGlossaryService? glossaryService = null,
        IPublicBlobCacheService? publicBlobCacheService = null,
        string tenant = TenantOptions.DefaultKey
    )
    {
        return new GlossaryCacheService(
            glossaryService: glossaryService ?? Mock.Of<IGlossaryService>(Strict),
            publicBlobCacheService: publicBlobCacheService ?? Mock.Of<IPublicBlobCacheService>(Strict),
            tenantOptions: new TenantOptions { Key = tenant }.ToOptionsWrapper(),
            logger: Mock.Of<ILogger<GlossaryCacheService>>()
        );
    }
}
