#nullable enable
using GovUk.Education.ExploreEducationStatistics.Admin.Options;
using GovUk.Education.ExploreEducationStatistics.Admin.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Services;

public class EmailTemplateService(
    IEmailService emailService,
    IOptions<AppOptions> appOptions,
    IOptions<NotifyOptions> notifyOptions
) : IEmailTemplateService
{
    public Either<ActionResult, Unit> SendInviteEmail(
        string email,
        HashSet<(
            string PublicationTitle,
            string ReleaseTitle,
            Guid PublicationId,
            Guid ReleaseVersionId
        )> preReleaseRolesInfo,
        HashSet<(string PublicationTitle, PublicationRole Role)> publicationRolesInfo
    )
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.InviteWithRolesTemplateId;

        // Each pre-release is listed as a GOV.UK Notify markdown link, so that the publication and release title
        // is itself the link to the pre-release page, rather than the full URL being displayed.
        var preReleaseList = preReleaseRolesInfo
            .OrderBy(rri => rri.PublicationTitle)
            .ThenBy(rri => rri.ReleaseTitle)
            .Select(rri =>
                $"* [{rri.PublicationTitle}, {rri.ReleaseTitle}]({BuildPreReleaseUrl(url, rri.PublicationId, rri.ReleaseVersionId)})"
            )
            .ToList();

        var publicationRoleList = publicationRolesInfo
            .OrderBy(pri => pri.PublicationTitle)
            .ThenBy(pri => pri.Role.ToString())
            .Select(pri => $"* {pri.PublicationTitle} - {pri.Role}")
            .ToList();

        var emailValues = new Dictionary<string, dynamic>
        {
            { "url", url },
            {
                "pre-release list",
                preReleaseList.IsNullOrEmpty()
                    ? "* No pre-release permissions granted"
                    : preReleaseList.JoinToString("\n")
            },
            {
                "publication role list",
                publicationRoleList.IsNullOrEmpty()
                    ? "* No publication permissions granted"
                    : publicationRoleList.JoinToString("\n")
            },
        };

        return emailService.SendEmail(email, template, emailValues);
    }

    public Either<ActionResult, Unit> SendPublicationRoleEmail(
        string email,
        string publicationTitle,
        PublicationRole role
    )
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.PublicationRoleTemplateId;

        var emailValues = new Dictionary<string, dynamic>
        {
            { "url", url },
            { "role", role.ToString() },
            { "publication", publicationTitle },
        };

        return emailService.SendEmail(email, template, emailValues);
    }

    public Either<ActionResult, Unit> SendDrafterInviteEmail(string email, string publicationTitle)
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.DrafterTemplateId;

        var emailValues = new Dictionary<string, dynamic> { { "url", url }, { "publication name", publicationTitle } };

        return emailService.SendEmail(email, template, emailValues);
    }

    public Either<ActionResult, Unit> SendPreReleaseInviteEmail(
        string email,
        string publicationTitle,
        string releaseTitle,
        bool isNewUser,
        Guid publicationId,
        Guid releaseVersionId,
        DateTimeOffset preReleaseWindowStart,
        DateTimeOffset publishScheduled
    )
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.PreReleaseTemplateId;

        var prereleaseUrl = BuildPreReleaseUrl(url, publicationId, releaseVersionId);

        var preReleaseWindowStartUkTimeZone = preReleaseWindowStart.ConvertToUkTimeZone();
        var publishScheduledUkTimeZone = publishScheduled.ConvertToUkTimeZone();

        // TODO EES-828 This time should depend on the Publisher schedule
        var publishScheduledTime = new TimeSpan(9, 30, 0);

        var preReleaseDay = FormatDayForEmail(preReleaseWindowStartUkTimeZone);
        var preReleaseTime = FormatTimeForEmail(preReleaseWindowStartUkTimeZone);
        var publishDay = FormatDayForEmail(publishScheduledUkTimeZone);
        var publishTime = FormatTimeForEmail(publishScheduledTime);

        var emailValues = new Dictionary<string, dynamic>
        {
            { "newUser", isNewUser ? "yes" : "no" },
            { "release name", releaseTitle },
            { "publication name", publicationTitle },
            { "prerelease link", prereleaseUrl },
            { "prerelease day", preReleaseDay },
            { "prerelease time", preReleaseTime },
            { "publish day", publishDay },
            { "publish time", publishTime },
        };

        return emailService.SendEmail(email, template, emailValues);
    }

    public Either<ActionResult, Unit> SendReleaseHigherReviewEmail(string email, ReleaseVersion releaseVersion)
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.ReleaseHigherReviewersTemplateId;

        var emailValues = new Dictionary<string, dynamic>
        {
            { "url", $"{url}/publication/{releaseVersion.Release.Publication.Id}/release/{releaseVersion.Id}/summary" },
            { "publication", releaseVersion.Release.Publication.Title },
            { "release", releaseVersion.Release.Title },
        };

        return emailService.SendEmail(email, template, emailValues);
    }

    public Either<ActionResult, Unit> SendMethodologyHigherReviewEmail(
        string email,
        Guid methodologyVersionId,
        string methodologyTitle
    )
    {
        var url = appOptions.Value.Url;
        var template = notifyOptions.Value.MethodologyHigherReviewersTemplateId;

        var emailValues = new Dictionary<string, dynamic>
        {
            { "url", $"{url}/methodology/{methodologyVersionId}/summary" },
            { "methodology", methodologyTitle },
        };

        return emailService.SendEmail(email, template, emailValues);
    }

    private static string BuildPreReleaseUrl(string url, Guid publicationId, Guid releaseVersionId) =>
        $"{url}/publication/{publicationId}/release/{releaseVersionId}/prerelease/content";

    private static string FormatTimeForEmail(DateTimeOffset dateTime)
    {
        return dateTime.ToString("HH:mm");
    }

    private static string FormatTimeForEmail(TimeSpan timeSpan)
    {
        return timeSpan.ToString(@"hh\:mm");
    }

    private static string FormatDayForEmail(DateTimeOffset dateTime)
    {
        return dateTime.ToString("dddd dd MMMM yyyy");
    }
}
