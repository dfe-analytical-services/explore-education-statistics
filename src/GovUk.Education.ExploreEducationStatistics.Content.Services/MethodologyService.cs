using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services;

public class MethodologyService : IMethodologyService
{
    private readonly ContentDbContext _contentDbContext;
    private readonly IPersistenceHelper<ContentDbContext> _persistenceHelper;
    private readonly IMethodologyVersionRepository _methodologyVersionRepository;
    private readonly IOptions<TenantOptions> _tenantOptions;

    public MethodologyService(
        ContentDbContext contentDbContext,
        IPersistenceHelper<ContentDbContext> persistenceHelper,
        IMethodologyVersionRepository methodologyVersionRepository,
        IOptions<TenantOptions> tenantOptions
    )
    {
        _contentDbContext = contentDbContext;
        _persistenceHelper = persistenceHelper;
        _methodologyVersionRepository = methodologyVersionRepository;
        _tenantOptions = tenantOptions;
    }

    public async Task<Either<ActionResult, MethodologyVersionViewModel>> GetLatestMethodologyBySlug(string slug)
    {
        return await _persistenceHelper
            .CheckEntityExists<Methodology>(query =>
                query
                    .Include(m => m.LatestPublishedVersion)
                    .Where(m =>
                        m.LatestPublishedVersion != null
                        && slug == (m.LatestPublishedVersion.AlternativeSlug ?? m.OwningPublicationSlug)
                    )
            ) // slug == mv.Slug doesn't translate
            .OnSuccess<ActionResult, Methodology, MethodologyVersionViewModel>(async methodology =>
            {
                var latestPublishedVersion = methodology.LatestPublishedVersion;

                if (latestPublishedVersion == null)
                {
                    return new NotFoundResult();
                }

                await _contentDbContext.Entry(latestPublishedVersion).Collection(m => m.Notes).LoadAsync();

                await _contentDbContext.Entry(latestPublishedVersion).Reference(m => m.MethodologyContent).LoadAsync();

                return MethodologyVersionViewModel.FromModel(
                    latestPublishedVersion,
                    await GetPublishedPublicationsForMethodology(latestPublishedVersion.MethodologyId)
                );
            });
    }

    public async Task<Either<ActionResult, List<AllMethodologiesThemeViewModel>>> GetSummariesTree()
    {
        var themes = await _contentDbContext
            .Themes.Include(theme => theme.Publications)
            .AsNoTracking()
            .Select(theme => new AllMethodologiesThemeViewModel
            {
                Id = theme.Id,
                Title = theme.Title,
                Tenant = theme.Tenant,
                Publications = theme
                    .Publications.Select(publication => new AllMethodologiesPublicationViewModel
                    {
                        Id = publication.Id,
                        Title = publication.Title,
                    })
                    .ToList(),
            })
            .ToListAsync();

        await themes
            .SelectMany(model => model.Publications)
            .ToAsyncEnumerable()
            .ForEachAwaitAsync(async publication =>
                publication.Methodologies = await BuildMethodologiesForPublication(publication.Id)
            );

        themes.ForEach(theme => theme.RemovePublicationNodesWithoutMethodologiesAndSort());

        return themes.Where(theme => theme.Publications.Any()).OrderBy(theme => theme.Title).ToList();
    }

    private async Task<List<PublicationSummaryViewModel>> GetPublishedPublicationsForMethodology(Guid methodologyId)
    {
        return await _contentDbContext
            .PublicationMethodologies.Include(pm => pm.Publication)
                .ThenInclude(p => p.Contact)
            .Where(pm => pm.MethodologyId == methodologyId && pm.Publication.LatestPublishedReleaseVersionId != null)
            .Select(pm => new PublicationSummaryViewModel
            {
                Id = pm.PublicationId,
                Title = pm.Publication.Title,
                Slug = pm.Publication.Slug,
                LatestReleaseSlug = pm.Publication.LatestPublishedReleaseVersion!.Release.Slug,
                Owner = pm.Owner,
                Contact = ContactViewModel.FromModel(pm.Publication.Contact),
            })
            .OrderBy(pvm => pvm.Title)
            .ToListAsync();
    }

    private async Task<List<MethodologyVersionSummaryViewModel>> BuildMethodologiesForPublication(Guid publicationId)
    {
        var latestPublishedMethodologies = await _methodologyVersionRepository.GetLatestPublishedVersionByPublication(
            publicationId
        );
        return latestPublishedMethodologies.Select(MethodologyVersionSummaryViewModel.FromModel).ToList();
    }

    public async Task<Either<ActionResult, List<MethodologySitemapItemViewModel>>> ListSitemapItems(
        CancellationToken cancellationToken = default
    )
    {
        var tenant = _tenantOptions.Value.Key;

        return await _contentDbContext
            .Methodologies.Include(m => m.LatestPublishedVersion)
                .ThenInclude(mv => mv!.Methodology)
            .Where(m => m.LatestPublishedVersion != null)
            // A methodology belongs to its owning publication's tenant, even if other tenants' publications adopt it.
            .Where(m => m.Publications.Any(pm => pm.Owner && pm.Publication.Theme.Tenant == tenant))
            .Select(m => m.LatestPublishedVersion)
            .OfType<MethodologyVersion>()
            .Select(mv => new MethodologySitemapItemViewModel { Slug = mv.Slug, LastModified = mv.Published })
            .ToListAsync(cancellationToken);
    }
}
