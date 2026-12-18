#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Queries;
using GovUk.Education.ExploreEducationStatistics.Data.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class ReleaseVersionRepository(
    ContentDbContext contentDbContext,
    StatisticsDbContext statisticsDbContext,
    IUserPublicationRoleRepository userPublicationRoleRepository,
    IOptions<TenantOptions> tenantOptions
) : IReleaseVersionRepository
{
    private readonly string _tenant = tenantOptions.Value.Key;

    public async Task<List<ReleaseVersion>> ListReleases(params ReleaseApprovalStatus[] releaseApprovalStatuses)
    {
        return await contentDbContext
            .ReleaseVersions.Include(rv => rv.Release)
                .ThenInclude(r => r.Publication)
            .Include(rv => rv.ReleaseStatuses)
            .Where(rv => releaseApprovalStatuses.Contains(rv.ApprovalStatus))
            .Where(rv => rv.Release.Publication.Theme.Tenant == _tenant)
            .ToListAsync();
    }

    public async Task<List<ReleaseVersion>> ListReleasesForUser(
        Guid userId,
        params ReleaseApprovalStatus[] releaseApprovalStatuses
    )
    {
        var userPublicationRoleIds = await userPublicationRoleRepository
            .Query()
            .WhereForUser(userId)
            .Select(upr => upr.PublicationId)
            .Distinct()
            .ToListAsync();

        return await contentDbContext
            .ReleaseVersions.Include(rv => rv.Release)
                .ThenInclude(r => r.Publication)
            .Include(rv => rv.ReleaseStatuses)
            .Where(rv => releaseApprovalStatuses.Contains(rv.ApprovalStatus))
            .Where(rv => userPublicationRoleIds.Contains(rv.Release.PublicationId))
            .Where(rv => rv.Release.Publication.Theme.Tenant == _tenant)
            .ToListAsync();
    }

    public async Task<Guid> CreateStatisticsDbReleaseAndSubjectHierarchy(Guid releaseVersionId)
    {
        var existingStatsReleaseVersion = await statisticsDbContext.ReleaseVersion.FirstOrDefaultAsync(rv =>
            rv.Id == releaseVersionId
        );

        if (existingStatsReleaseVersion == null)
        {
            var releaseVersion = await contentDbContext.ReleaseVersions.FirstAsync(rv => rv.Id == releaseVersionId);

            statisticsDbContext.ReleaseVersion.Add(
                new Data.Model.ReleaseVersion { Id = releaseVersionId, PublicationId = releaseVersion.PublicationId }
            );
        }

        var releaseSubject = new ReleaseSubject { ReleaseVersionId = releaseVersionId, Subject = new Subject() };

        statisticsDbContext.ReleaseSubject.Add(releaseSubject);
        await statisticsDbContext.SaveChangesAsync();

        return releaseSubject.SubjectId;
    }
}
