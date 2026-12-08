namespace GovUk.Education.ExploreEducationStatistics.Admin.ViewModels.Statistics;

public class FootnoteViewModel
{
    public Guid Id { get; set; }
    public string Content { get; set; }
    public Dictionary<Guid, FootnoteSubjectViewModel> Subjects { get; set; }

    public RolloverItemStatusViewModel? RolloverStatus { get; set; }
}
