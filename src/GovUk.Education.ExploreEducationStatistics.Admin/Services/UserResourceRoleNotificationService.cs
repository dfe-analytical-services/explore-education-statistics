#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Exceptions;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Enums;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Queries;
using Microsoft.EntityFrameworkCore;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class UserResourceRoleNotificationService(
    ContentDbContext contentDbContext,
    IPreReleaseService preReleaseService,
    IUserRepository userRepository,
    IEmailTemplateService emailTemplateService,
    IUserPreReleaseRoleRepository userPreReleaseRoleRepository,
    IUserPublicationRoleRepository userPublicationRoleRepository,
    TimeProvider timeProvider
) : IUserResourceRoleNotificationService
{
    public async Task NotifyUserOfInvite(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindUser(userId, cancellationToken);

        if (user.Active)
        {
            throw new ArgumentException($"User with ID {userId} is already active and does not need notifying.");
        }

        // Pre-release roles for release versions which are not yet approved are intentionally excluded from the
        // invite email, and are not marked as sent. This mirrors adding a pre-release user via the pre-release access
        // page, where no email is sent until the release version is approved. At that point, ReleaseApprovalService
        // sends the full pre-release email (with the pre-release day and time) to each pre-release role that has not
        // yet been sent an email. Marking them as sent here would cause those users to be skipped.
        var pendingUserPreReleaseRoles = await userPreReleaseRoleRepository
            .Query(ResourceRoleFilter.PendingOnly)
            .AsNoTracking()
            .WhereForUser(user.Id)
            .Where(uprr => uprr.ReleaseVersion.ApprovalStatus == ReleaseApprovalStatus.Approved)
            .Select(uprr => new
            {
                uprr.Id,
                PublicationTitle = uprr.ReleaseVersion.Release.Publication.Title,
                ReleaseTitle = uprr.ReleaseVersion.Release.Title,
                uprr.ReleaseVersion.Release.PublicationId,
                uprr.ReleaseVersionId,
            })
            .ToListAsync(cancellationToken);

        var pendingUserPublicationRoles = await userPublicationRoleRepository
            .Query(ResourceRoleFilter.PendingOnly)
            .AsNoTracking()
            .WhereForUser(user.Id)
            .Select(upr => new
            {
                upr.Id,
                PublicationTitle = upr.Publication.Title,
                upr.Role,
            })
            .ToListAsync(cancellationToken);

        var preReleaseRolesInfo = pendingUserPreReleaseRoles
            .Select(uprr => (uprr.PublicationTitle, uprr.ReleaseTitle, uprr.PublicationId, uprr.ReleaseVersionId))
            .ToHashSet();

        var publicationRolesInfo = pendingUserPublicationRoles
            .Select(upr => (upr.PublicationTitle, upr.Role))
            .ToHashSet();

        var utcNow = timeProvider.GetUtcNow();

        await contentDbContext.RequireTransaction(async () =>
        {
            // Doing it in this order will technically set a `SentDate` slightly before the email is actually sent.
            // But if we did it the other way, and the database transaction failed after sending the email, then we
            // would have sent an email for multiple roles which have an unmarked `SentDate`.
            // At least this way, if the email fails to send, the database transaction will be rolled back.
            // We could do something more 'proper' using a queueing mechanism, but this is sufficient for now.

            foreach (var userPreReleaseRole in pendingUserPreReleaseRoles)
            {
                await userPreReleaseRoleRepository.MarkEmailAsSent(
                    userPreReleaseRoleId: userPreReleaseRole.Id,
                    dateSent: utcNow,
                    cancellationToken: cancellationToken
                );
            }

            foreach (var pendingUserPublicationRole in pendingUserPublicationRoles)
            {
                await userPublicationRoleRepository.MarkEmailAsSent(
                    userPublicationRoleId: pendingUserPublicationRole.Id,
                    dateSent: utcNow,
                    cancellationToken: cancellationToken
                );
            }

            emailTemplateService
                .SendInviteEmail(
                    email: user.Email,
                    preReleaseRolesInfo: preReleaseRolesInfo,
                    publicationRolesInfo: publicationRolesInfo
                )
                .OrThrow(_ => throw new EmailSendFailedException($"Failed to send user invite email to {user.Email}."));
        });
    }

    public async Task NotifyUserOfNewPublicationRole(
        Guid userPublicationRoleId,
        CancellationToken cancellationToken = default
    )
    {
        var userPublicationRole = await CheckUserPublicationRoleExists(userPublicationRoleId, cancellationToken);

        await contentDbContext.RequireTransaction(async () =>
        {
            // Doing it in this order will technically set a `SentDate` slightly before the email is actually sent.
            // But if we did it the other way, and the database transaction failed after sending the email, then we
            // would have sent an email for a role which has an unmarked `SentDate`.
            // At least this way, if the email fails to send, the database transaction will be rolled back.
            // We could do something more 'proper' using a queueing mechanism, but this is sufficient for now.
            await userPublicationRoleRepository.MarkEmailAsSent(
                userPublicationRoleId: userPublicationRoleId,
                cancellationToken: cancellationToken
            );

            emailTemplateService
                .SendPublicationRoleEmail(
                    email: userPublicationRole.User.Email,
                    publicationTitle: userPublicationRole.Publication.Title,
                    role: userPublicationRole.Role
                )
                .OrThrow(_ =>
                    throw new EmailSendFailedException(
                        $"Failed to send publication role email for role with ID {userPublicationRoleId}."
                    )
                );
        });
    }

    public async Task NotifyUserOfNewDrafterRole(
        Guid userPublicationRoleId,
        CancellationToken cancellationToken = default
    )
    {
        var userPublicationRole = await CheckUserPublicationRoleExists(userPublicationRoleId, cancellationToken);

        var isDrafterRole = userPublicationRole.Role == PublicationRole.Drafter;

        if (!isDrafterRole)
        {
            throw new ArgumentException("Expected the provided publication role ID to correspond to a Drafter role.");
        }

        await contentDbContext.RequireTransaction(async () =>
        {
            // Doing it in this order will technically set a `SentDate` slightly before the email is actually sent.
            // But if we did it the other way, and the database transaction failed after sending the email, then we
            // would have sent an email for a role which has an unmarked `SentDate`.
            // At least this way, if the email fails to send, the database transaction will be rolled back.
            // We could do something more 'proper' using a queueing mechanism, but this is sufficient for now.
            await userPublicationRoleRepository.MarkEmailAsSent(
                userPublicationRoleId: userPublicationRoleId,
                cancellationToken: cancellationToken
            );

            emailTemplateService
                .SendDrafterInviteEmail(
                    email: userPublicationRole.User.Email,
                    publicationTitle: userPublicationRole.Publication.Title
                )
                .OrThrow(_ => throw new EmailSendFailedException($"Failed to send drafter invite email."));
        });
    }

    public async Task NotifyUserOfNewPreReleaseRole(
        Guid userPreReleaseRoleId,
        CancellationToken cancellationToken = default
    )
    {
        var userPreReleaseRole = await CheckUserPreReleaseRoleExists(userPreReleaseRoleId, cancellationToken);

        var isNewUser = !userPreReleaseRole.User.Active;

        var preReleaseWindow = preReleaseService.GetPreReleaseWindow(userPreReleaseRole.ReleaseVersion);

        await contentDbContext.RequireTransaction(async () =>
        {
            // Doing it in this order will technically set a `SentDate` slightly before the email is actually sent.
            // But if we did it the other way, and the database transaction failed after sending the email, then we
            // would have sent an email for a role which has an unmarked `SentDate`.
            // At least this way, if the email fails to send, the database transaction will be rolled back.
            // We could do something more 'proper' using a queueing mechanism, but this is sufficient for now.
            await userPreReleaseRoleRepository.MarkEmailAsSent(
                userPreReleaseRoleId: userPreReleaseRoleId,
                cancellationToken: cancellationToken
            );

            emailTemplateService
                .SendPreReleaseInviteEmail(
                    email: userPreReleaseRole.User.Email,
                    publicationTitle: userPreReleaseRole.ReleaseVersion.Release.Publication.Title,
                    releaseTitle: userPreReleaseRole.ReleaseVersion.Release.Title,
                    isNewUser: isNewUser,
                    publicationId: userPreReleaseRole.ReleaseVersion.Release.PublicationId,
                    releaseVersionId: userPreReleaseRole.ReleaseVersionId,
                    preReleaseWindowStart: preReleaseWindow.Start,
                    publishScheduled: userPreReleaseRole.ReleaseVersion.PublishScheduled!.Value
                )
                .OrThrow(_ => new EmailSendFailedException(
                    $"Failed to send pre-release role email for role with ID {userPreReleaseRoleId}."
                ));
        });
    }

    private async Task<UserPublicationRole> CheckUserPublicationRoleExists(
        Guid userPublicationRoleId,
        CancellationToken cancellationToken
    )
    {
        return await userPublicationRoleRepository
                .Query(ResourceRoleFilter.AllButExpired)
                .AsNoTracking()
                .Include(upr => upr.User)
                .Include(upr => upr.Publication)
                .SingleOrDefaultAsync(upr => upr.Id == userPublicationRoleId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"A non-expired publication role with ID {userPublicationRoleId} does not exist."
            );
        ;
    }

    private async Task<UserPreReleaseRole> CheckUserPreReleaseRoleExists(
        Guid userPreReleaseRoleId,
        CancellationToken cancellationToken
    )
    {
        // Intentionally not using AsNoTracking.
        // This entity is updated in ReleaseApprovalService.CreateReleaseStatus, but SaveChanges occurs
        // after NotifyUserOfNewPreReleaseRole (in this class), which requires ReleaseVersion.PublishScheduled.
        // Using AsNoTracking causes PublishScheduled to be null.
        // Reordering to notify after SaveChanges would avoid this, but breaks
        // unit tests because the in-memory provider does not support transactions.
        return await userPreReleaseRoleRepository
                .Query(ResourceRoleFilter.AllButExpired)
                .Include(uprr => uprr.User)
                .Include(uprr => uprr.ReleaseVersion)
                    .ThenInclude(rv => rv.Release)
                        .ThenInclude(r => r.Publication)
                .SingleOrDefaultAsync(uprr => uprr.Id == userPreReleaseRoleId, cancellationToken)
            ?? throw new KeyNotFoundException(
                $"A non-expired pre-release role with ID {userPreReleaseRoleId} does not exist."
            );
    }

    private async Task<User> FindUser(Guid userId, CancellationToken cancellationToken)
    {
        return await userRepository.FindUserById(userId, cancellationToken)
            ?? throw new KeyNotFoundException($"User with ID {userId} does not exist.");
    }
}
