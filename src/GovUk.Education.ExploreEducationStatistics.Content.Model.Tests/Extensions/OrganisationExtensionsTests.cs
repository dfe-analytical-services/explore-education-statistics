using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using Xunit;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Extensions;

public abstract class OrganisationExtensionsTests
{
    private readonly DataFixture _dataFixture = new();

    public class OrderByTitleWithDepartmentForEducationFirstTests : OrganisationExtensionsTests
    {
        [Fact]
        public void WhenDepartmentForEducationExists_ReturnsItFirstThenOthersOrderedByTitle()
        {
            // Arrange
            var organisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle(Organisation.DepartmentForEducationTitle))
                .ForIndex(2, s => s.SetTitle("Organisation A"))
                .ForIndex(3, s => s.SetTitle("Organisation B"))
                .GenerateArray(4);

            // Act
            var result = organisations.OrderByTitleWithDepartmentForEducationFirst();

            // Assert
            string[] expectedTitles =
            [
                Organisation.DepartmentForEducationTitle,
                "Organisation A",
                "Organisation B",
                "Organisation C",
            ];

            Assert.Equal(expectedTitles, result.Select(o => o.Title));
        }

        [Fact]
        public void WhenDepartmentForEducationDoesNotExist_ReturnsOrganisationsOrderedByTitle()
        {
            // Arrange
            var organisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle("Organisation A"))
                .ForIndex(2, s => s.SetTitle("Organisation B"))
                .GenerateArray(3);

            // Act
            var result = organisations.OrderByTitleWithDepartmentForEducationFirst();

            // Assert
            string[] expectedTitles = ["Organisation A", "Organisation B", "Organisation C"];

            Assert.Equal(expectedTitles, result.Select(o => o.Title));
        }

        [Fact]
        public void WhenTitlesDifferByCaseOrAccent_ReturnsOrganisationsInInvariantCultureOrder()
        {
            // Arrange
            var organisations = _dataFixture
                .DefaultOrganisation()
                .ForIndex(0, s => s.SetTitle("Organisation C"))
                .ForIndex(1, s => s.SetTitle("organisation a"))
                .ForIndex(2, s => s.SetTitle("ORGANISATION A"))
                .ForIndex(3, s => s.SetTitle("Organisation É"))
                .ForIndex(4, s => s.SetTitle(Organisation.DepartmentForEducationTitle))
                .ForIndex(5, s => s.SetTitle("Organisation A"))
                .ForIndex(6, s => s.SetTitle("organisation b"))
                .ForIndex(7, s => s.SetTitle("Organisation E"))
                .GenerateArray(8);

            // Act
            var result = organisations.OrderByTitleWithDepartmentForEducationFirst();

            // Assert
            // Titles which differ only by case or accent are kept together rather than ordered by character code,
            // with lower case before upper case, and unaccented before accented
            string[] expectedTitles =
            [
                Organisation.DepartmentForEducationTitle,
                "organisation a",
                "Organisation A",
                "ORGANISATION A",
                "organisation b",
                "Organisation C",
                "Organisation E",
                "Organisation É",
            ];

            Assert.Equal(expectedTitles, result.Select(o => o.Title));
        }

        [Fact]
        public void WhenNoOrganisationsExist_ReturnsEmpty()
        {
            // Arrange
            Organisation[] organisations = [];

            // Act
            var result = organisations.OrderByTitleWithDepartmentForEducationFirst();

            // Assert
            Assert.Empty(result);
        }
    }
}
