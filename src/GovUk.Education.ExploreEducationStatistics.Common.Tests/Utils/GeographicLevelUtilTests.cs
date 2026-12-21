#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using Xunit;

namespace GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils;

public static class GeographicLevelUtilTests
{
    public class CsvColumnTests
    {
        [Fact]
        public void CsvColumns()
        {
            var columns = GeographicLevel.Country.CsvColumns();

            Assert.Equal(new[] { "country_code" }, columns.Codes);
            Assert.Equal("country_name", columns.Name);
        }

        [Fact]
        public void CsvNameColumn()
        {
            Assert.Equal("country_name", GeographicLevel.Country.CsvNameColumn());
        }

        [Fact]
        public void CsvCodeColumn()
        {
            Assert.Equal(new[] { "country_code" }, GeographicLevel.Country.CsvCodeColumns());
        }

        [Theory]
        [MemberData(nameof(GeographicLevelColumns))]
        public void CsvColumnsToGeographicLevel(string column, GeographicLevel level)
        {
            Assert.Equal(level, GeographicLevelUtils.CsvColumnsToGeographicLevel[column]);
        }

        public static IEnumerable<object[]> GeographicLevelColumns()
        {
            return EnumUtil
                .GetEnums<GeographicLevel>()
                .SelectMany(level =>
                {
                    var columns = new List<string>(level.CsvCodeColumns()) { level.CsvNameColumn() };

                    return columns.Select(column => new object[] { column, level });
                });
        }

        [Fact]
        public void CsvColumns_Campus()
        {
            var columns = GeographicLevel.Campus.CsvColumns();

            Assert.Equal(new[] { "campus_code" }, columns.Codes);
            Assert.Equal("campus_name", columns.Name);
        }
    }

    public class IsSoleGeographicLevelTests
    {
        [Theory]
        [InlineData(GeographicLevel.Country)]
        [InlineData(GeographicLevel.School)]
        [InlineData(GeographicLevel.Campus)]
        public void SingleLevel_ReturnsTrue(GeographicLevel level)
        {
            Assert.True(new[] { level }.IsSoleGeographicLevel());
        }

        [Theory]
        [InlineData(GeographicLevel.School)]
        [InlineData(GeographicLevel.Provider)]
        [InlineData(GeographicLevel.Institution)]
        public void CampusParentAndCampus_ReturnsTrue(GeographicLevel parentLevel)
        {
            Assert.True(new[] { parentLevel, GeographicLevel.Campus }.IsSoleGeographicLevel());
        }

        [Fact]
        public void NonParentLevelAndCampus_ReturnsFalse()
        {
            Assert.False(new[] { GeographicLevel.LocalAuthority, GeographicLevel.Campus }.IsSoleGeographicLevel());
        }

        [Fact]
        public void TwoLevelsWithoutCampus_ReturnsFalse()
        {
            Assert.False(new[] { GeographicLevel.Country, GeographicLevel.School }.IsSoleGeographicLevel());
        }

        [Fact]
        public void MixedLevelsWithCampusParentAndCampus_ReturnsFalse()
        {
            Assert.False(
                new[]
                {
                    GeographicLevel.Country,
                    GeographicLevel.LocalAuthority,
                    GeographicLevel.School,
                    GeographicLevel.Campus,
                }.IsSoleGeographicLevel()
            );
        }

        [Fact]
        public void NoLevels_ReturnsFalse()
        {
            Assert.False(Array.Empty<GeographicLevel>().IsSoleGeographicLevel());
        }
    }
}
