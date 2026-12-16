#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using Microsoft.AspNetCore.Mvc;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

/// <summary>Actions a person takes on a rolled-over data file while it's being reviewed.</summary>
public interface IRolloverDataFileService
{
    /// <summary>
    /// Keeps a rolled-over data file's data as it is. It and the data blocks and footnotes that only use it graduate
    /// straight away.
    /// </summary>
    Task<Either<ActionResult, Unit>> ConfirmDataFileUnchanged(Guid releaseVersionId, Guid fileId);
}
