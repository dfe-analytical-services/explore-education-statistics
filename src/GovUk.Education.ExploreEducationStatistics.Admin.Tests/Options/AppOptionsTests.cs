#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Options;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Options;

public class AppOptionsTests
{
    public class GetPermittedEmbedUrlDomainsTests
    {
        [Fact]
        public void NotSet_ReturnsDefaultDomains()
        {
            var options = new AppOptions();

            Assert.Equal(AppOptions.DefaultPermittedEmbedUrlDomains, options.GetPermittedEmbedUrlDomains());
        }

        [Theory]
        [InlineData("none")]
        [InlineData(" None ")]
        [InlineData("")]
        public void None_ReturnsNoDomains(string permittedEmbedUrlDomains)
        {
            var options = new AppOptions { PermittedEmbedUrlDomains = permittedEmbedUrlDomains };

            Assert.Empty(options.GetPermittedEmbedUrlDomains());
        }

        [Fact]
        public void CommaSeparatedDomains_ReturnsTrimmedDomains()
        {
            var options = new AppOptions
            {
                PermittedEmbedUrlDomains = "https://dashboards.example.com/, https://apps.example.com,,",
            };

            Assert.Equal(
                ["https://dashboards.example.com", "https://apps.example.com"],
                options.GetPermittedEmbedUrlDomains()
            );
        }
    }
}
