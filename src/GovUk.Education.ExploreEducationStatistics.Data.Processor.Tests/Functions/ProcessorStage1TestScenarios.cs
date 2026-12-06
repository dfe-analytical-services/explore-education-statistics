namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Tests.Functions;

public class SmallCsvStage1Scenario : IProcessorStage1TestScenario
{
    private readonly Guid _subjectId;

    public SmallCsvStage1Scenario(Guid? subjectId = null)
    {
        _subjectId = subjectId ?? Guid.NewGuid();
    }

    public string GetFilenameUnderTest()
    {
        return "small-csv.csv";
    }

    public Guid GetSubjectId()
    {
        return _subjectId;
    }

    public int GetExpectedTotalRows()
    {
        return 16;
    }

    public int GetExpectedImportableRows()
    {
        return 16;
    }
}

/// <summary>
/// A file with only School and Campus rows. Campus doesn't affect whether School is the sole level,
/// so all the rows are importable.
/// </summary>
public class SchoolAndCampusStage1Scenario : IProcessorStage1TestScenario
{
    private readonly Guid _subjectId = Guid.NewGuid();

    public string GetFilenameUnderTest()
    {
        return "school-and-campus-rows.csv";
    }

    public Guid GetSubjectId()
    {
        return _subjectId;
    }

    public int GetExpectedTotalRows()
    {
        return 8;
    }

    public int GetExpectedImportableRows()
    {
        return 8;
    }
}

/// <summary>
/// A file with Local Authority, School and Campus rows. School isn't the sole level, so the
/// 4 School and Campus rows are ignored and only the 4 Local Authority rows are importable.
/// </summary>
public class MixedLevelsWithSchoolAndCampusStage1Scenario : IProcessorStage1TestScenario
{
    private readonly Guid _subjectId = Guid.NewGuid();

    public string GetFilenameUnderTest()
    {
        return "ignored-school-and-campus-rows.csv";
    }

    public Guid GetSubjectId()
    {
        return _subjectId;
    }

    public int GetExpectedTotalRows()
    {
        return 8;
    }

    public int GetExpectedImportableRows()
    {
        return 4;
    }
}

public interface IProcessorStage1TestScenario
{
    string GetFilenameUnderTest();

    Guid GetSubjectId();

    int GetExpectedTotalRows();

    int GetExpectedImportableRows();
}
