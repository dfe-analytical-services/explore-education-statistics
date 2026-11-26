using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Queries;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Releases.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services.Releases;

public class ReleaseSearchableDocumentsService(ContentDbContext contentDbContext) : IReleaseSearchableDocumentsService
{
    public async Task<Either<ActionResult, ReleaseSearchableDocumentDto>> GetLatestReleaseAsSearchableDocument(
        string publicationSlug,
        CancellationToken cancellationToken = default
    ) =>
        await GetPublicationBySlug(publicationSlug, cancellationToken)
            .OnSuccess(publication =>
                GetReleaseVersionWithContent(publication.LatestPublishedReleaseVersionId!.Value, cancellationToken)
                    .OnSuccess(ReleaseSearchableDocumentDto.FromReleaseVersion)
            );

    public async Task<ReleaseSearchableDocumentPublicationDto[]> GetReleaseSearchableDocumentPublications(
        Guid? themeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await contentDbContext
            .Publications.AsNoTracking()
            .Where(p =>
                // Is published
                p.LatestPublishedReleaseVersionId.HasValue
                // Is not superseded/archived
                && (p.SupersededById == null || !p.SupersededBy!.LatestPublishedReleaseVersionId.HasValue)
            )
            .Where(p => themeId == null || p.ThemeId == themeId)
            .OrderBy(p => p.Slug)
            .Select(p => new ReleaseSearchableDocumentPublicationDto
            {
                PublicationId = p.Id,
                PublicationSlug = p.Slug,
                LatestReleaseId = p.LatestPublishedReleaseVersion!.ReleaseId,
                LatestReleaseSlug = p.LatestPublishedReleaseVersion.Release.Slug,
            })
            .ToArrayAsync(cancellationToken);

    private async Task<Either<ActionResult, Publication>> GetPublicationBySlug(
        string publicationSlug,
        CancellationToken cancellationToken
    ) =>
        await contentDbContext
            .Publications.AsNoTracking()
            .WhereHasPublishedRelease()
            .SingleOrNotFoundAsync(p => p.Slug == publicationSlug, cancellationToken);

    private Task<Either<ActionResult, ReleaseVersion>> GetReleaseVersionWithContent(
        Guid releaseVersionId,
        CancellationToken cancellationToken
    ) =>
        contentDbContext
            .ReleaseVersions.AsNoTracking()
            .AsSplitQuery()
            .Include(rv => rv.Release.Publication.Theme)
            .Include(rv => rv.PublishingOrganisations)
            .Include(rv => rv.Content)
                .ThenInclude(cs => cs.Content)
            .SingleOrNotFoundAsync(rv => rv.Id == releaseVersionId, cancellationToken);
}
