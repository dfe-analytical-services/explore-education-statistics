#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;

public class TenantOptionsServiceCollectionExtensionsTests
{
    [Fact]
    public void AddTenantOptions_KeyMissing_UsesEes()
    {
        Assert.Equal("ees", GetTenantKey(new Dictionary<string, string?>()));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AddTenantOptions_KeyBlank_UsesEes(string key)
    {
        Assert.Equal("ees", GetTenantKey(new Dictionary<string, string?> { ["Tenant:Key"] = key }));
    }

    [Fact]
    public void AddTenantOptions_KeySet_UsesKey()
    {
        Assert.Equal("egs", GetTenantKey(new Dictionary<string, string?> { ["Tenant:Key"] = "egs" }));
    }

    private static string GetTenantKey(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        using var provider = new ServiceCollection().AddTenantOptions(configuration).BuildServiceProvider();

        return provider.GetRequiredService<IOptions<TenantOptions>>().Value.Key;
    }
}
