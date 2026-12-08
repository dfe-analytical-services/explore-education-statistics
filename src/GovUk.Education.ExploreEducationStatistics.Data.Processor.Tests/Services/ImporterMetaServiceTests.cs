#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;
using Moq;
using Xunit;
using static Moq.MockBehavior;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Tests.Services;

public class ImporterMetaServiceTests
{
    [Fact]
    public void ReadMetaCsv_IndicatorGroupLabelsDifferOnlyInCase_Throws()
    {
        var service = new ImporterMetaService(Mock.Of<IGuidGenerator>(Strict));

        var exception = Assert.Throws<InvalidOperationException>(() =>
            service.ReadMetaCsv(
                metaFileCsvHeaders: ["col_name", "col_type", "label", "indicator_grouping", "indicator_unit"],
                metaFileRows:
                [
                    ["indicator_a", "Indicator", "Indicator A", "Indicator group", ""],
                    ["indicator_b", "Indicator", "Indicator B", "INDICATOR GROUP", ""],
                    ["indicator_c", "Indicator", "Indicator C", "Other group", ""],
                ],
                subjectId: Guid.NewGuid()
            )
        );

        Assert.Equal(
            "Indicator groups have the same label with different casing: 'Indicator group', 'INDICATOR GROUP'",
            exception.Message
        );
    }
}
