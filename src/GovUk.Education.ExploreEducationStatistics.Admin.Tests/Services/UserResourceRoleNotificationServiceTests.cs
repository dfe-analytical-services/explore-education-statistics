#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Exceptions;
using GovUk.Education.ExploreEducationStatistics.Admin.Models;
using GovUk.Education.ExploreEducationStatistics.Admin.Services;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Enums;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Fixtures;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Tests.Services;

public abstract class UserResourceRoleNotificationServiceTests
{
    private readonly DataFixture _dataFixture = new();

    public class NotifyUserOfInviteTests : UserResourceRoleNotificationServiceTests
    {
        [Fact]
        public async Task Success()
        {
            User inactiveUser = _dataFixture.DefaultUserWithPendingInvite();

            var publicationRolesForTargetUser = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(inactiveUser)
                .WithPublication(_dataFixture.DefaultPublication())
                .GenerateList(3);
            var preReleaseRolesForTargetUser = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(inactiveUser)
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                )
                .GenerateList(3);

            // These ones should be filtered out, and not marked as sent, as their release versions are not yet
            // approved. They will be sent the pre-release email when their release versions are approved.
            var unapprovedReleaseVersions = _dataFixture
                .DefaultReleaseVersion()
                .WithApprovalStatuses([ReleaseApprovalStatus.Draft, ReleaseApprovalStatus.HigherLevelReview])
                .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                .GenerateList(2);
            var unapprovedPreReleaseRolesForTargetUser = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(inactiveUser)
                .ForIndex(0, s => s.SetReleaseVersion(unapprovedReleaseVersions[0]))
                .ForIndex(1, s => s.SetReleaseVersion(unapprovedReleaseVersions[1]))
                .GenerateList(2);

            // These ones should be filtered out as they're for a different user
            var publicationRolesForOtherUser = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(_dataFixture.DefaultUserWithPendingInvite())
                .WithPublication(_dataFixture.DefaultPublication())
                .GenerateList(3);
            var preReleaseRolesForOtherUser = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUserWithPendingInvite())
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                )
                .GenerateList(3);

            var allUserPublicationRoles = publicationRolesForTargetUser.Concat(publicationRolesForOtherUser).ToList();
            var allUserPreReleaseRoles = preReleaseRolesForTargetUser
                .Concat(unapprovedPreReleaseRolesForTargetUser)
                .Concat(preReleaseRolesForOtherUser)
                .ToList();

            var preReleaseRolesInfo = preReleaseRolesForTargetUser
                .Select(uprr =>
                    (
                        uprr.ReleaseVersion.Release.Publication.Title,
                        uprr.ReleaseVersion.Release.Title,
                        uprr.ReleaseVersion.Release.PublicationId,
                        uprr.ReleaseVersionId
                    )
                )
                .ToHashSet();

            var publicationRolesInfo = publicationRolesForTargetUser
                .Select(upr => (upr.Publication.Title, upr.Role))
                .ToHashSet();

            var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);
            // Set up the current time in UTC
            var timeProvider = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));

            userRepository
                .Setup(r => r.FindUserById(inactiveUser.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inactiveUser);

            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.PendingOnly, [.. allUserPublicationRoles]);

            foreach (var publicationRole in publicationRolesForTargetUser)
            {
                userPublicationRoleRepository
                    .Setup(r =>
                        r.MarkEmailAsSent(publicationRole.Id, timeProvider.GetUtcNow(), It.IsAny<CancellationToken>())
                    )
                    .Returns(Task.CompletedTask);
            }

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.PendingOnly, [.. allUserPreReleaseRoles]);

            foreach (var preReleaseRole in preReleaseRolesForTargetUser)
            {
                userPreReleaseRoleRepository
                    .Setup(r =>
                        r.MarkEmailAsSent(preReleaseRole.Id, timeProvider.GetUtcNow(), It.IsAny<CancellationToken>())
                    )
                    .Returns(Task.CompletedTask);
            }

            emailTemplateService
                .Setup(s => s.SendInviteEmail(inactiveUser.Email, preReleaseRolesInfo, publicationRolesInfo))
                .Returns(Unit.Instance);

            var service = BuildService(
                userRepository: userRepository.Object,
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object,
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object,
                timeProvider: timeProvider
            );

            await service.NotifyUserOfInvite(userId: inactiveUser.Id);

            MockUtils.VerifyAllMocks(
                userRepository,
                userPublicationRoleRepository,
                userPreReleaseRoleRepository,
                emailTemplateService
            );
        }

        [Fact]
        public async Task UserIsActive_ThrowsArgumentException()
        {
            User activeUser = _dataFixture.DefaultUser();

            var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);

            userRepository
                .Setup(r => r.FindUserById(activeUser.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(activeUser);

            var service = BuildService(userRepository: userRepository.Object);

            await Assert.ThrowsAsync<ArgumentException>(async () =>
                await service.NotifyUserOfInvite(userId: activeUser.Id)
            );

            MockUtils.VerifyAllMocks(userRepository);
        }

        [Fact]
        public async Task UserDoesNotExist_ThrowsKeyNotFoundException()
        {
            var userId = Guid.NewGuid();

            var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);

            userRepository.Setup(r => r.FindUserById(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

            var service = BuildService(userRepository: userRepository.Object);

            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
                await service.NotifyUserOfInvite(userId: userId)
            );

            MockUtils.VerifyAllMocks(userRepository);
        }

        [Fact]
        public async Task SendingEmailFails_ThrowsEmailSendFailedException()
        {
            User inactiveUser = _dataFixture.DefaultUserWithPendingInvite();

            var userPublicationRoles = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(inactiveUser)
                .WithPublication(_dataFixture.DefaultPublication())
                .GenerateList(3);
            var userPreReleaseRoles = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(inactiveUser)
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithApprovalStatus(ReleaseApprovalStatus.Approved)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                )
                .GenerateList(3);

            var preReleaseRolesInfo = userPreReleaseRoles
                .Select(uprr =>
                    (
                        uprr.ReleaseVersion.Release.Publication.Title,
                        uprr.ReleaseVersion.Release.Title,
                        uprr.ReleaseVersion.Release.PublicationId,
                        uprr.ReleaseVersionId
                    )
                )
                .ToHashSet();

            var publicationRolesInfo = userPublicationRoles
                .Select(upr => (upr.Publication.Title, upr.Role))
                .ToHashSet();

            var userRepository = new Mock<IUserRepository>(MockBehavior.Strict);
            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);
            // Set up the current time in UTC
            var timeProvider = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));

            userRepository
                .Setup(r => r.FindUserById(inactiveUser.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inactiveUser);

            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.PendingOnly, [.. userPublicationRoles]);

            foreach (var publicationRole in userPublicationRoles)
            {
                userPublicationRoleRepository
                    .Setup(r =>
                        r.MarkEmailAsSent(publicationRole.Id, timeProvider.GetUtcNow(), It.IsAny<CancellationToken>())
                    )
                    .Returns(Task.CompletedTask);
            }

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.PendingOnly, [.. userPreReleaseRoles]);

            foreach (var preReleaseRole in userPreReleaseRoles)
            {
                userPreReleaseRoleRepository
                    .Setup(r =>
                        r.MarkEmailAsSent(preReleaseRole.Id, timeProvider.GetUtcNow(), It.IsAny<CancellationToken>())
                    )
                    .Returns(Task.CompletedTask);
            }

            emailTemplateService
                .Setup(s => s.SendInviteEmail(inactiveUser.Email, preReleaseRolesInfo, publicationRolesInfo))
                .Returns(new BadRequestResult());

            var service = BuildService(
                userRepository: userRepository.Object,
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object,
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object,
                timeProvider: timeProvider
            );

            await Assert.ThrowsAsync<EmailSendFailedException>(async () =>
                await service.NotifyUserOfInvite(userId: inactiveUser.Id)
            );

            MockUtils.VerifyAllMocks(
                userRepository,
                userPublicationRoleRepository,
                userPreReleaseRoleRepository,
                emailTemplateService
            );
        }
    }

    public class NotifyUserOfNewPublicationRoleTests : UserResourceRoleNotificationServiceTests
    {
        [Fact]
        public async Task Success()
        {
            UserPublicationRole userPublicationRole = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(_dataFixture.DefaultUser())
                .WithPublication(_dataFixture.DefaultPublication());

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            userPublicationRoleRepository
                .Setup(r => r.MarkEmailAsSent(userPublicationRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userPublicationRole);

            emailTemplateService
                .Setup(s =>
                    s.SendPublicationRoleEmail(
                        userPublicationRole.User.Email,
                        userPublicationRole.Publication.Title,
                        userPublicationRole.Role
                    )
                )
                .Returns(Unit.Instance);

            var service = BuildService(
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object
            );

            await service.NotifyUserOfNewPublicationRole(userPublicationRole.Id);

            MockUtils.VerifyAllMocks(userPublicationRoleRepository, emailTemplateService);
        }

        [Fact]
        public async Task RoleDoesNotExist_ThrowsKeyNotFoundException()
        {
            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            var service = BuildService(userPublicationRoleRepository: userPublicationRoleRepository.Object);

            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
                await service.NotifyUserOfNewPublicationRole(Guid.NewGuid())
            );

            MockUtils.VerifyAllMocks(userPublicationRoleRepository);
        }

        [Fact]
        public async Task SendingEmailFails_ThrowsEmailSendFailedException()
        {
            UserPublicationRole userPublicationRole = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(_dataFixture.DefaultUser())
                .WithPublication(_dataFixture.DefaultPublication());

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            userPublicationRoleRepository
                .Setup(r => r.MarkEmailAsSent(userPublicationRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userPublicationRole);

            emailTemplateService
                .Setup(s =>
                    s.SendPublicationRoleEmail(
                        userPublicationRole.User.Email,
                        userPublicationRole.Publication.Title,
                        userPublicationRole.Role
                    )
                )
                .Returns(new BadRequestResult());

            var service = BuildService(
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object
            );

            await Assert.ThrowsAsync<EmailSendFailedException>(async () =>
                await service.NotifyUserOfNewPublicationRole(userPublicationRole.Id)
            );

            MockUtils.VerifyAllMocks(userPublicationRoleRepository, emailTemplateService);
        }
    }

    public class NotifyUserOfNewDrafterRolesTests : UserResourceRoleNotificationServiceTests
    {
        [Fact]
        public async Task Success()
        {
            User user = _dataFixture.DefaultUser();
            Publication publication = _dataFixture.DefaultPublication();

            UserPublicationRole userDrafterRole = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(user)
                .WithPublication(publication)
                .WithRole(PublicationRole.Drafter);

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userDrafterRole);
            userPublicationRoleRepository
                .Setup(r => r.MarkEmailAsSent(userDrafterRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            emailTemplateService
                .Setup(s => s.SendDrafterInviteEmail(user.Email, publication.Title))
                .Returns(Unit.Instance);

            var service = BuildService(
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object
            );

            await service.NotifyUserOfNewDrafterRole(userDrafterRole.Id);

            MockUtils.VerifyAllMocks(userPublicationRoleRepository, emailTemplateService);
        }

        [Fact]
        public async Task RoleDoesNotExist_ThrowsKeyNotFoundException()
        {
            var existingUserDrafterRoles = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(_dataFixture.DefaultUser())
                .WithPublication(_dataFixture.DefaultPublication())
                .WithRole(PublicationRole.Drafter)
                .GenerateList(3);

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, [.. existingUserDrafterRoles]);

            var service = BuildService(userPublicationRoleRepository: userPublicationRoleRepository.Object);

            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
                await service.NotifyUserOfNewDrafterRole(Guid.NewGuid())
            );

            MockUtils.VerifyAllMocks(userPublicationRoleRepository);
        }

        [Fact]
        public async Task RoleIsNotDrafterRole_ThrowsArgumentException()
        {
            UserPublicationRole existingUserApproverRole = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(_dataFixture.DefaultUser())
                .WithPublication(_dataFixture.DefaultPublication())
                .WithRole(PublicationRole.Approver);

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, existingUserApproverRole);

            var service = BuildService(userPublicationRoleRepository: userPublicationRoleRepository.Object);

            await Assert.ThrowsAsync<ArgumentException>(async () =>
                await service.NotifyUserOfNewDrafterRole(existingUserApproverRole.Id)
            );

            MockUtils.VerifyAllMocks(userPublicationRoleRepository);
        }

        [Fact]
        public async Task SendingEmailFails_ThrowsEmailSendFailedException()
        {
            User user = _dataFixture.DefaultUser();
            Publication publication = _dataFixture.DefaultPublication();

            UserPublicationRole userDrafterRole = _dataFixture
                .DefaultUserPublicationRole()
                .WithUser(user)
                .WithPublication(publication)
                .WithRole(PublicationRole.Drafter);

            var userPublicationRoleRepository = new Mock<IUserPublicationRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            userPublicationRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userDrafterRole);
            userPublicationRoleRepository
                .Setup(r => r.MarkEmailAsSent(userDrafterRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            emailTemplateService
                .Setup(s => s.SendDrafterInviteEmail(user.Email, publication.Title))
                .Returns(new BadRequestResult());

            var service = BuildService(
                emailTemplateService: emailTemplateService.Object,
                userPublicationRoleRepository: userPublicationRoleRepository.Object
            );

            await Assert.ThrowsAsync<EmailSendFailedException>(async () =>
                await service.NotifyUserOfNewDrafterRole(userDrafterRole.Id)
            );

            MockUtils.VerifyAllMocks(userPublicationRoleRepository, emailTemplateService);
        }
    }

    public class NotifyUserOfNewPreReleaseRoleTests : UserResourceRoleNotificationServiceTests
    {
        [Fact]
        public async Task Success_ActiveUser()
        {
            var scheduledPublishDate = DateTimeOffset.UtcNow.AddDays(7);

            UserPreReleaseRole userPreReleaseRole = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUser()) // Active user
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithPublishScheduled(scheduledPublishDate)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                );

            var preReleaseWindow = new PreReleaseWindow
            {
                Start = DateTimeOffset.UtcNow.AddDays(1),
                ScheduledPublishDate = scheduledPublishDate,
            };

            var preReleaseService = new Mock<IPreReleaseService>(MockBehavior.Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            preReleaseService
                .Setup(s => s.GetPreReleaseWindow(userPreReleaseRole.ReleaseVersion))
                .Returns(preReleaseWindow);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userPreReleaseRole);
            userPreReleaseRoleRepository
                .Setup(r => r.MarkEmailAsSent(userPreReleaseRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            emailTemplateService
                .Setup(s =>
                    s.SendPreReleaseInviteEmail(
                        userPreReleaseRole.User.Email,
                        userPreReleaseRole.ReleaseVersion.Release.Publication.Title,
                        userPreReleaseRole.ReleaseVersion.Release.Title,
                        false, // Not a new user due to being active
                        userPreReleaseRole.ReleaseVersion.Release.PublicationId,
                        userPreReleaseRole.ReleaseVersionId,
                        preReleaseWindow.Start,
                        userPreReleaseRole.ReleaseVersion.PublishScheduled!.Value
                    )
                )
                .Returns(Unit.Instance);

            var service = BuildService(
                preReleaseService: preReleaseService.Object,
                emailTemplateService: emailTemplateService.Object,
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
            );

            await service.NotifyUserOfNewPreReleaseRole(userPreReleaseRole.Id);

            MockUtils.VerifyAllMocks(preReleaseService, userPreReleaseRoleRepository, emailTemplateService);
        }

        [Fact]
        public async Task Success_InactiveUser()
        {
            var scheduledPublishDate = DateTimeOffset.UtcNow.AddDays(7);

            UserPreReleaseRole userPreReleaseRole = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUserWithPendingInvite()) // Inactive user
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithPublishScheduled(scheduledPublishDate)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                );

            var preReleaseWindow = new PreReleaseWindow
            {
                Start = DateTimeOffset.UtcNow.AddDays(1),
                ScheduledPublishDate = scheduledPublishDate,
            };

            var preReleaseService = new Mock<IPreReleaseService>(MockBehavior.Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            preReleaseService
                .Setup(s => s.GetPreReleaseWindow(userPreReleaseRole.ReleaseVersion))
                .Returns(preReleaseWindow);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userPreReleaseRole);
            userPreReleaseRoleRepository
                .Setup(r => r.MarkEmailAsSent(userPreReleaseRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            emailTemplateService
                .Setup(s =>
                    s.SendPreReleaseInviteEmail(
                        userPreReleaseRole.User.Email,
                        userPreReleaseRole.ReleaseVersion.Release.Publication.Title,
                        userPreReleaseRole.ReleaseVersion.Release.Title,
                        true, // Is new user due to pending invite
                        userPreReleaseRole.ReleaseVersion.Release.PublicationId,
                        userPreReleaseRole.ReleaseVersionId,
                        preReleaseWindow.Start,
                        userPreReleaseRole.ReleaseVersion.PublishScheduled!.Value
                    )
                )
                .Returns(Unit.Instance);

            var service = BuildService(
                preReleaseService: preReleaseService.Object,
                emailTemplateService: emailTemplateService.Object,
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
            );

            await service.NotifyUserOfNewPreReleaseRole(userPreReleaseRole.Id);

            MockUtils.VerifyAllMocks(preReleaseService, userPreReleaseRoleRepository, emailTemplateService);
        }

        [Fact]
        public async Task SendingEmailFails_ThrowsEmailSendFailedException()
        {
            var scheduledPublishDate = DateTimeOffset.UtcNow.AddDays(7);

            UserPreReleaseRole userPreReleaseRole = _dataFixture
                .DefaultUserPreReleaseRole()
                .WithUser(_dataFixture.DefaultUser()) // Active user
                .WithReleaseVersion(
                    _dataFixture
                        .DefaultReleaseVersion()
                        .WithPublishScheduled(scheduledPublishDate)
                        .WithRelease(_dataFixture.DefaultRelease().WithPublication(_dataFixture.DefaultPublication()))
                );

            var preReleaseWindow = new PreReleaseWindow
            {
                Start = DateTimeOffset.UtcNow.AddDays(1),
                ScheduledPublishDate = scheduledPublishDate,
            };

            var preReleaseService = new Mock<IPreReleaseService>(MockBehavior.Strict);
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            var emailTemplateService = new Mock<IEmailTemplateService>(MockBehavior.Strict);

            preReleaseService
                .Setup(s => s.GetPreReleaseWindow(userPreReleaseRole.ReleaseVersion))
                .Returns(preReleaseWindow);

            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, userPreReleaseRole);
            userPreReleaseRoleRepository
                .Setup(r => r.MarkEmailAsSent(userPreReleaseRole.Id, null, It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            emailTemplateService
                .Setup(s =>
                    s.SendPreReleaseInviteEmail(
                        userPreReleaseRole.User.Email,
                        userPreReleaseRole.ReleaseVersion.Release.Publication.Title,
                        userPreReleaseRole.ReleaseVersion.Release.Title,
                        false, // Not a new user due to being active
                        userPreReleaseRole.ReleaseVersion.Release.PublicationId,
                        userPreReleaseRole.ReleaseVersionId,
                        preReleaseWindow.Start,
                        userPreReleaseRole.ReleaseVersion.PublishScheduled!.Value
                    )
                )
                .Returns(new BadRequestResult());

            var service = BuildService(
                preReleaseService: preReleaseService.Object,
                emailTemplateService: emailTemplateService.Object,
                userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object
            );

            await Assert.ThrowsAsync<EmailSendFailedException>(async () =>
                await service.NotifyUserOfNewPreReleaseRole(userPreReleaseRole.Id)
            );

            MockUtils.VerifyAllMocks(preReleaseService, userPreReleaseRoleRepository, emailTemplateService);
        }

        [Fact]
        public async Task RoleDoesNotExist_ThrowsKeyNotFoundException()
        {
            var userPreReleaseRoleRepository = new Mock<IUserPreReleaseRoleRepository>(MockBehavior.Strict);
            userPreReleaseRoleRepository.SetupQuery(ResourceRoleFilter.AllButExpired, []);

            var service = BuildService(userPreReleaseRoleRepository: userPreReleaseRoleRepository.Object);

            await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
                await service.NotifyUserOfNewPreReleaseRole(Guid.NewGuid())
            );

            MockUtils.VerifyAllMocks(userPreReleaseRoleRepository);
        }
    }

    private static UserResourceRoleNotificationService BuildService(
        ContentDbContext? contentDbContext = null,
        IPreReleaseService? preReleaseService = null,
        IUserRepository? userRepository = null,
        IEmailTemplateService? emailTemplateService = null,
        IUserPreReleaseRoleRepository? userPreReleaseRoleRepository = null,
        IUserPublicationRoleRepository? userPublicationRoleRepository = null,
        TimeProvider? timeProvider = null
    )
    {
        contentDbContext ??= DbUtils.InMemoryApplicationDbContext();

        return new(
            contentDbContext: contentDbContext,
            preReleaseService: preReleaseService ?? Mock.Of<IPreReleaseService>(MockBehavior.Strict),
            userRepository: userRepository ?? Mock.Of<IUserRepository>(MockBehavior.Strict),
            emailTemplateService: emailTemplateService ?? Mock.Of<IEmailTemplateService>(MockBehavior.Strict),
            userPreReleaseRoleRepository: userPreReleaseRoleRepository
                ?? Mock.Of<IUserPreReleaseRoleRepository>(MockBehavior.Strict),
            userPublicationRoleRepository: userPublicationRoleRepository
                ?? Mock.Of<IUserPublicationRoleRepository>(MockBehavior.Strict),
            timeProvider ?? new FakeTimeProvider(DateTimeOffset.UtcNow)
        );
    }
}
