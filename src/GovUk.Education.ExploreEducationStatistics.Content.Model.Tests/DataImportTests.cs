using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Content.Model.DataImportStatus;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model.Tests;

public class DataImportTests
{
    private static readonly List<DataImportStatus> StatusesWithZeroProgress = new List<DataImportStatus>
    {
        CANCELLING,
        QUEUED,
        FAILED,
        NOT_FOUND,
    };

    private const int StagePercentageComplete = 50;

    [Fact]
    public void PercentageComplete_Stage1()
    {
        var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = STAGE_1 };

        Assert.Equal(StagePercentageComplete * 0.1, import.PercentageComplete());
    }

    [Fact]
    public void PercentageComplete_Stage2()
    {
        var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = STAGE_2 };

        Assert.Equal(100 * 0.1 + StagePercentageComplete * 0.1, import.PercentageComplete());
    }

    [Fact]
    public void PercentageComplete_Stage3()
    {
        var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = STAGE_3 };

        Assert.Equal(100 * 0.1 + 100 * 0.1 + StagePercentageComplete * 0.8, import.PercentageComplete());
    }

    [Fact]
    public void PercentageComplete_Cancelled()
    {
        var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = CANCELLED };

        Assert.Equal(100, import.PercentageComplete());
    }

    [Fact]
    public void PercentageComplete_Complete()
    {
        var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = COMPLETE };

        Assert.Equal(100, import.PercentageComplete());
    }

    [Fact]
    public void PercentageComplete_StatusesWhichShouldHaveZeroProgress()
    {
        StatusesWithZeroProgress.ForEach(status =>
        {
            var import = new DataImport { StagePercentageComplete = StagePercentageComplete, Status = status };

            Assert.Equal(0, import.PercentageComplete());
        });
    }

    [Theory]
    [InlineData(new[] { GeographicLevel.School })]
    [InlineData(new[] { GeographicLevel.School, GeographicLevel.Campus })]
    [InlineData(new[] { GeographicLevel.Provider, GeographicLevel.Campus })]
    [InlineData(new[] { GeographicLevel.Institution, GeographicLevel.Campus })]
    public void HasSoleGeographicLevel_True(GeographicLevel[] levels)
    {
        var import = new DataImport { GeographicLevels = levels.ToHashSet() };

        Assert.True(import.HasSoleGeographicLevel());
    }

    [Theory]
    [InlineData(new[] { GeographicLevel.LocalAuthority, GeographicLevel.School })]
    [InlineData(new[] { GeographicLevel.LocalAuthority, GeographicLevel.Campus })]
    [InlineData(
        new[]
        {
            GeographicLevel.Country,
            GeographicLevel.LocalAuthority,
            GeographicLevel.School,
            GeographicLevel.Campus,
        }
    )]
    public void HasSoleGeographicLevel_False(GeographicLevel[] levels)
    {
        var import = new DataImport { GeographicLevels = levels.ToHashSet() };

        Assert.False(import.HasSoleGeographicLevel());
    }

    [Fact]
    public void HasSoleGeographicLevel_NoLevels_False()
    {
        Assert.False(new DataImport { GeographicLevels = null }.HasSoleGeographicLevel());
    }
}
