using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Predicates;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Queries;
using GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.DataSets;

public class DataSetSearchableDocumentsService(ContentDbContext contentDbContext) : IDataSetSearchableDocumentsService
{
    public async Task<Either<ActionResult, DataSetSearchableDocumentDto[]>> GetReleaseDataSetSearchableDocuments(
        string publicationSlug,
        string releaseSlug,
        CancellationToken cancellationToken = default
    ) =>
        await GetPublicationBySlug(publicationSlug, cancellationToken)
            .OnSuccess(publication =>
                contentDbContext
                    .ReleaseVersions.AsNoTracking()
                    .LatestReleaseVersions(publication.Id, releaseSlug, publishedOnly: true)
                    .SingleOrNotFoundAsync(cancellationToken)
            )
            .OnSuccess(releaseVersion =>
                GetDataSetSearchableDocuments(
                    DataSetReleaseFiles().Where(rf => rf.ReleaseVersionId == releaseVersion.Id),
                    cancellationToken
                )
            );

    public async Task<Either<ActionResult, DataSetSearchableDocumentDto[]>> GetPublicationDataSetSearchableDocuments(
        string publicationSlug,
        CancellationToken cancellationToken = default
    ) =>
        await GetPublicationBySlug(publicationSlug, cancellationToken)
            .OnSuccess(publication =>
                GetDataSetSearchableDocuments(
                    DataSetReleaseFilesOf(
                        contentDbContext.ReleaseVersions.LatestReleaseVersions(publication.Id, publishedOnly: true)
                    ),
                    cancellationToken
                )
            );

    public async Task<DataSetSearchableDocumentKeyDto[]> GetDataSetSearchableDocumentKeys(
        CancellationToken cancellationToken = default
    ) =>
        await DataSetReleaseFilesOfLatestPublishedReleaseVersions()
            .Select(rf => new DataSetSearchableDocumentKeyDto
            {
                PublicationId = rf.ReleaseVersion.Release.PublicationId,
                ReleaseId = rf.ReleaseVersion.ReleaseId,
                FileId = rf.FileId,
            })
            .ToArrayAsync(cancellationToken);

    public async Task<DataSetSearchableDocumentPublicationDto[]> GetDataSetSearchableDocumentPublications(
        Guid? themeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await DataSetReleaseFilesOfLatestPublishedReleaseVersions()
            .Where(rf => themeId == null || rf.ReleaseVersion.Release.Publication.ThemeId == themeId)
            .Select(rf => new DataSetSearchableDocumentPublicationDto
            {
                PublicationId = rf.ReleaseVersion.Release.PublicationId,
                PublicationSlug = rf.ReleaseVersion.Release.Publication.Slug,
            })
            .Distinct()
            .OrderBy(publication => publication.PublicationSlug)
            .ToArrayAsync(cancellationToken);

    private async Task<Either<ActionResult, Publication>> GetPublicationBySlug(
        string publicationSlug,
        CancellationToken cancellationToken
    ) =>
        await contentDbContext
            .Publications.AsNoTracking()
            .WhereHasPublishedRelease()
            .SingleOrNotFoundAsync(p => p.Slug == publicationSlug, cancellationToken);

    private IQueryable<ReleaseFile> DataSetReleaseFiles() =>
        contentDbContext
            .ReleaseFiles.AsNoTracking()
            .Where(rf => rf.File.Type == FileType.Data && rf.File.ReplacingId == null);

    private IQueryable<ReleaseFile> DataSetReleaseFilesOf(IQueryable<ReleaseVersion> releaseVersions) =>
        DataSetReleaseFiles().Join(releaseVersions, rf => rf.ReleaseVersionId, rv => rv.Id, (rf, _) => rf);

    private IQueryable<ReleaseFile> DataSetReleaseFilesOfLatestPublishedReleaseVersions() =>
        DataSetReleaseFilesOf(contentDbContext.ReleaseVersions.LatestReleaseVersions(publishedOnly: true))
            // When publishing a release version, the Publisher saves the release version's Published date first and
            // the publication's LatestPublishedReleaseVersionId afterwards, in separate calls with no transaction.
            // For a publication's first release version, this means there's a moment where the release version is
            // published but the publication has no LatestPublishedReleaseVersionId yet.
            // Excluding publications in this state keeps the results consistent with the other endpoints that use
            // GetPublicationBySlug, which for validation only finds publications with a LatestPublishedReleaseVersionId.
            .Where(rf => rf.ReleaseVersion.Release.Publication.LatestPublishedReleaseVersionId != null);

    private static async Task<DataSetSearchableDocumentDto[]> GetDataSetSearchableDocuments(
        IQueryable<ReleaseFile> releaseFiles,
        CancellationToken cancellationToken
    )
    {
        var results = await releaseFiles
            .AsSplitQuery()
            .Include(rf => rf.File)
                .ThenInclude(f => f.DataSetFileVersionGeographicLevels)
            .Include(rf => rf.ReleaseVersion)
                .ThenInclude(rv => rv.PublishingOrganisations)
            .Include(rf => rf.ReleaseVersion.Release.Publication.Theme)
            .Include(rf => rf.ReleaseVersion.Release.Publication.SupersededBy)
            .ToListAsync(cancellationToken);

        return
        [
            .. results
                .Select(DataSetSearchableDocumentDto.FromReleaseFile)
                .OrderBy(document => document.ReleaseSlug, StringComparer.InvariantCulture)
                .ThenBy(document => document.Title, StringComparer.InvariantCulture)
                .ThenBy(document => document.FileId),
        ];
    }
}
