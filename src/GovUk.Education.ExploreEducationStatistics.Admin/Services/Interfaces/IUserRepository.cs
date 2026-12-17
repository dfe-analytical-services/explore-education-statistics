#nullable enable
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using static GovUk.Education.ExploreEducationStatistics.Admin.Models.GlobalRoles;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;

public interface IUserRepository
{
    Task<User?> FindPendingUserInviteByEmail(string email, CancellationToken cancellationToken = default);

    Task<User?> FindActiveUserByEmail(string email, CancellationToken cancellationToken = default);

    Task<User?> FindActiveUserById(Guid userId, CancellationToken cancellationToken = default);

    Task<User?> FindUserByEmail(string email, CancellationToken cancellationToken = default);

    Task<User?> FindUserById(Guid userId, CancellationToken cancellationToken = default);

    Task<User> FindDeletedUserPlaceholder(CancellationToken cancellationToken = default);

    Task<User> UpdateGlobalRole(Guid userId, Role newRole, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new user invite, or resets an existing inactive user's invite.
    /// </summary>
    /// <param name="role">
    /// The global role to set. For a new user, an expired invite or a soft-deleted user this defaults to
    /// <see cref="Role.StandardUser"/> if not supplied. For a pending invite, the existing global role is only
    /// overridden if a role is explicitly supplied.
    /// </param>
    Task<User> CreateOrUpdate(
        string email,
        Guid createdById,
        Role? role = null,
        DateTimeOffset? createdDate = null,
        CancellationToken cancellationToken = default
    );

    Task SoftDeleteUser(Guid activeUserId, Guid deletedById, CancellationToken cancellationToken = default);
}
