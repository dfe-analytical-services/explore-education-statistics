#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;

public interface IFileRepository
{
    // At least the data processor's functionTimeout, so a claim this old can't belong to an export still running.
    public static readonly TimeSpan ParquetExportClaimTimeout = TimeSpan.FromHours(4);

    public Task Delete(Guid id);

    public Task<File> Get(Guid id);

    Task<File> Create(
        Guid releaseVersionId,
        string filename,
        long contentLength,
        string contentType,
        FileType type,
        Guid createdById,
        Guid? newFileId = null
    );

    Task<bool> ClaimParquetExport(Guid id, DateTime now, CancellationToken cancellationToken = default);

    Task ReleaseParquetExport(Guid id, CancellationToken cancellationToken = default);
}
