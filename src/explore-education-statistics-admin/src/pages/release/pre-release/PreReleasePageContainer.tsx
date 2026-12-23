import { useTenant } from '@common/contexts/TenantContext';
import NavBar from '@admin/components/NavBar';
import Page from '@admin/components/Page';
import RouteSwitch from '@admin/components/RouteSwitch';
import { useAuthContext } from '@admin/contexts/AuthContext';
import { useConfig } from '@admin/contexts/ConfigContext';
import preReleasePageRoutes from '@admin/routes/preReleasePageRoutes';
import { preReleaseNavRoutes } from '@admin/routes/preReleaseRoutes';
import { ReleaseRouteParams } from '@admin/routes/releaseRoutes';
import permissionService, {
  PreReleaseWindowStatus,
} from '@admin/services/permissionService';
import preReleaseService, {
  PreReleaseSummary,
} from '@admin/services/preReleaseService';
import useNavRoutes from '@admin/hooks/useNavRoutes';
import LoadingSpinner from '@common/components/LoadingSpinner';
import NotificationBanner from '@common/components/NotificationBanner';
import { useErrorControl } from '@common/contexts/ErrorControlContext';
import useAsyncRetry from '@common/hooks/useAsyncRetry';
import { formatInTimeZone } from 'date-fns-tz';
import React from 'react';
import { useParams } from 'react-router';

interface Model {
  preReleaseWindowStatus: PreReleaseWindowStatus;
  preReleaseSummary: PreReleaseSummary;
}

export const calculatePraPeriodAdvice = (
  start: Date,
  scheduledPublishDate: Date,
): string => {
  const dateOfPraStart = formatInTimeZone(
    start,
    'Europe/London',
    'd MMMM yyyy',
  );
  const timeOfPraStart = formatInTimeZone(start, 'Europe/London', 'HH:mm');
  const dateScheduledForPublish = formatInTimeZone(
    scheduledPublishDate,
    'Europe/London',
    'd MMMM yyyy',
  );

  return `Pre-release access will be available from ${dateOfPraStart} at ${timeOfPraStart} until it is published on ${dateScheduledForPublish}.`;
};

const PreReleasePageContainer = () => {
  const { service } = useTenant();
  const { publicationId, releaseVersionId } =
    useParams<ReleaseRouteParams>() as ReleaseRouteParams;

  const config = useConfig();
  const { user } = useAuthContext();

  const { errorPages, handleError } = useErrorControl();

  const { navBarRoutes } = useNavRoutes(preReleaseNavRoutes, {
    publicationId,
    releaseVersionId,
  });

  const { value: model, isLoading } = useAsyncRetry<
    Model | undefined
  >(async () => {
    try {
      const preReleaseWindowStatus =
        await permissionService.getPreReleaseWindowStatus(releaseVersionId);

      if (preReleaseWindowStatus.access === 'NoneSet') {
        errorPages.forbidden();
        return undefined;
      }

      const preReleaseSummary =
        await preReleaseService.getPreReleaseSummary(releaseVersionId);
      return {
        preReleaseWindowStatus,
        preReleaseSummary,
      };
    } catch (err) {
      handleError(err);
      return undefined;
    }
  }, [errorPages, releaseVersionId]);

  const renderPage = () => {
    if (!model) {
      return null;
    }

    const {
      preReleaseWindowStatus: { access, start, scheduledPublishDate },
      preReleaseSummary: {
        contactEmail,
        contactTeam,
        releaseSlug,
        releaseTitle,
        publicationSlug,
        publicationTitle,
      },
    } = model;

    if (access === 'After') {
      return (
        <>
          <h1>Pre-release access has ended</h1>

          <>
            <p>
              The <strong>{releaseTitle}</strong> release of{' '}
              <strong>{publicationTitle}</strong> has now been published on the{' '}
              {service.nameMidSentence} service.
            </p>

            <a
              href={`${config.publicAppUrl}/find-statistics/${publicationSlug}/${releaseSlug}`}
              rel="noopener noreferrer"
              data-testid="release-url"
            >
              View this release
            </a>
          </>
        </>
      );
    }

    if (access === 'Before') {
      return (
        <>
          <h1>Pre-release access is not yet available</h1>

          <p>
            Pre-release access for the <strong>{releaseTitle}</strong> release
            of <strong>{publicationTitle}</strong> is not yet available.
          </p>

          <p>{calculatePraPeriodAdvice(start, scheduledPublishDate)}</p>

          <p>
            If you believe that this release should be available and you are
            having problems accessing please contact the{' '}
            <a href={`mailto:${contactEmail}`}>production team</a>.
          </p>
        </>
      );
    }

    if (access === 'Within') {
      return (
        <>
          <NotificationBanner
            heading="If you have an enquiry about this release contact:"
            title="Contact"
          >
            <p>
              {`${contactTeam}: `}
              <a
                className='class="govuk-notification-banner__link"'
                href={`mailto:${contactEmail}`}
              >
                {contactEmail}
              </a>
            </p>
          </NotificationBanner>
          <NavBar
            className="govuk-!-margin-top-0"
            routes={navBarRoutes}
            label="Pre-release"
          />

          <RouteSwitch routes={preReleasePageRoutes} />
        </>
      );
    }

    return null;
  };

  return (
    <Page
      breadcrumbs={
        user && user.permissions.canAccessAnalystPages
          ? [{ name: 'Pre-release access' }]
          : []
      }
      homePath={user?.permissions.canAccessAnalystPages ? '/' : ''}
    >
      <LoadingSpinner loading={isLoading}>{renderPage()}</LoadingSpinner>
    </Page>
  );
};

export default PreReleasePageContainer;
