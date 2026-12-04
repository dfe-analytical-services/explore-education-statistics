#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Content.Model.Repository;

public class FileRepository : IFileRepository
{
    private readonly ContentDbContext _contentDbContext;

    public FileRepository(ContentDbContext contentDbContext)
    {
        _contentDbContext = contentDbContext;
    }

    public async Task Delete(Guid id)
    {
        var file = await Get(id);
        _contentDbContext.Files.Remove(file);

        await _contentDbContext.SaveChangesAsync();
    }

    public async Task<File> Get(Guid id)
    {
        return await _contentDbContext.Files.SingleAsync(f => f.Id == id);
    }

    public async Task<File> Create(
        Guid releaseVersionId,
        string filename,
        long contentLength,
        string contentType,
        FileType type,
        Guid createdById,
        Guid? newFileId = null
    )
    {
        var file = new File
        {
            Id = newFileId ?? Guid.NewGuid(),
            RootPath = releaseVersionId,
            Filename = filename,
            ContentLength = contentLength,
            ContentType = contentType,
            Type = type,
            CreatedById = createdById,
        };

        await _contentDbContext.Files.AddAsync(file);
        await _contentDbContext.SaveChangesAsync();

        return file;
    }

    public async Task<bool> ClaimParquetExport(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        var staleBefore = now - IFileRepository.ParquetExportClaimTimeout;

        var claimed = await _contentDbContext
            .Files.Where(f =>
                f.Id == id && !f.HasParquet && (f.ParquetExportStarted == null || f.ParquetExportStarted < staleBefore)
            )
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.ParquetExportStarted, now), cancellationToken);

        return claimed == 1;
    }

    public async Task ReleaseParquetExport(Guid id, CancellationToken cancellationToken = default)
    {
        await _contentDbContext
            .Files.Where(f => f.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.ParquetExportStarted, (DateTime?)null), cancellationToken);
    }
}
