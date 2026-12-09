#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

/// <summary>Doesn't check permissions: only call it from services that already have.</summary>
public interface IRolloverDependentsService
{
    Task<Dictionary<Guid, RolloverItemStatusViewModel>> GetStatuses(
        Guid releaseVersionId,
        RolloverReviewItemType itemType
    );
}
