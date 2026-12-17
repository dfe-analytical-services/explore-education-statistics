import Link from '@admin/components/Link';
import releaseDataPageTabs from '@admin/pages/release/data/utils/releaseDataPageTabs';
import { releasePreReleaseAccessPageTabs } from '@admin/pages/release/pre-release/ReleasePreReleaseAccessPage';
import { methodologyStatusRoute } from '@admin/routes/methodologyRoutes';
import {
  releaseContentRoute,
  releaseDataBlocksRoute,
  releaseDataRoute,
  releaseFootnotesRoute,
  releasePreReleaseAccessRoute,
  ReleaseRouteParams,
  releaseStatusRoute,
} from '@admin/routes/releaseRoutes';
import RolloverChecklistSummary from '@admin/pages/release/components/RolloverChecklistSummary';
import RolloverChecklistErrorCode from '@admin/services/types/rolloverChecklistErrorCode';
import {
  ReleaseVersion,
  ReleaseVersionChecklistError,
  ReleaseVersionChecklistWarning,
} from '@admin/services/releaseVersionService';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import { publicationMethodologiesRoute } from '@admin/routes/publicationRoutes';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import React, { useMemo } from 'react';
import { generatePath } from 'react-router';
import { useQuery } from '@tanstack/react-query';

interface ChecklistMessage {
  message: string;
  link?: string;
}

interface Props {
  releaseVersion: ReleaseVersion;
}

const ReleaseStatusChecklist = ({ releaseVersion }: Props) => {
  const { data: checklist, isLoading } = useQuery(
    releaseVersionQueries.getChecklist(releaseVersion.id),
  );

  const { errors: allErrors = [], warnings = [] } = checklist ?? {};

  // The rollover errors are shown in their own box instead.
  const errors = useMemo(
    () =>
      allErrors.filter(
        error =>
          !(RolloverChecklistErrorCode as readonly string[]).includes(
            error.code,
          ),
      ),
    [allErrors],
  );

  const hasRolloverErrors = errors.length < allErrors.length;

  const releaseRouteParams = useMemo<ReleaseRouteParams>(
    () => ({
      releaseVersionId: releaseVersion.id,
      publicationId: releaseVersion.publicationId,
    }),
    [releaseVersion.id, releaseVersion.publicationId],
  );

  const apiDataSetsTabRoute = `${generatePath(
    releaseDataRoute.fullPath,
    releaseRouteParams,
  )}#${releaseDataPageTabs.apiDataSets.id}`;

  const errorDetails = useMemo<ChecklistMessage[]>(() => {
    const dataUploadsTabRoute = `${generatePath(
      releaseDataRoute.fullPath,
      releaseRouteParams,
    )}#${releaseDataPageTabs.dataUploads.id}`;

    return errors.map(error => {
      switch (error.code) {
        case 'DataFileImportsMustBeCompleted':
          return {
            message: 'All data imports must be completed',
            link: dataUploadsTabRoute,
          };
        case 'DataFileReplacementsMustBeCompleted':
          return {
            message: 'All data file replacements must be completed',
            link: dataUploadsTabRoute,
          };
        case 'PublicDataGuidanceRequired':
          return {
            message:
              'All summary information must be completed on the data guidance page',
            link: `${generatePath(
              releaseDataRoute.fullPath,
              releaseRouteParams,
            )}#${releaseDataPageTabs.dataGuidance.id}`,
          };
        case 'ReleaseNoteRequired':
          return {
            message:
              'A public release note for this amendment is required, add this near the top of the content page',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'EmptyContentSectionExists':
          return {
            message: 'Release content should not contain any empty sections',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'GenericSectionsContainEmptyHtmlBlock':
          return {
            message: 'Release content should not contain empty text blocks',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'RelatedDashboardsSectionContainsEmptyHtmlBlock':
          return {
            message:
              'Release content should not contain an empty related dashboards section',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'ReleaseMustContainKeyStatOrNonEmptyHeadlineBlock':
          return {
            message:
              'Release must contain a key statistic or a non-empty headline text block',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'SummarySectionContainsEmptyHtmlBlock':
          return {
            message:
              'Release content should not contain an empty summary section',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'WarningSectionContainsEmptyHtmlBlock':
          return {
            message:
              'Release content should not contain an empty warning section. Please either add the required warning text or remove the warning block entirely',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'PublicApiDataSetImportsMustBeCompleted':
          return {
            message: 'All public API data set processing must be completed',
            link: apiDataSetsTabRoute,
          };
        case 'PublicApiDataSetCancellationsMustBeResolved':
          return {
            message:
              'All cancelled public API data sets must be removed or completed',
            link: apiDataSetsTabRoute,
          };
        case 'PublicApiDataSetFailuresMustBeResolved':
          return {
            message:
              'All failed public API data sets must be retried or removed',
            link: apiDataSetsTabRoute,
          };
        case 'PublicApiDataSetMappingsMustBeCompleted':
          return {
            message: 'All public API data set mappings must be completed',
            link: apiDataSetsTabRoute,
          };
        default:
          // Show error code, even if there is no mapping,
          // as this is better than having invisible errors.
          return {
            message: (error as ReleaseVersionChecklistError).code,
          };
      }
    });
  }, [errors, releaseRouteParams, apiDataSetsTabRoute]);

  const warningDetails = useMemo<ChecklistMessage[]>(() => {
    return warnings.map(warning => {
      switch (warning.code) {
        case 'MethodologyNotApproved':
          return {
            message: 'A methodology for this publication is not yet approved',
            link: generatePath(methodologyStatusRoute.fullPath, {
              methodologyId: warning.methodologyId,
            }),
          };
        case 'NoDataFiles':
          return {
            message: 'No data files uploaded',
            link: `${generatePath(
              releaseDataRoute.fullPath,
              releaseRouteParams,
            )}#${releaseDataPageTabs.dataUploads.id}`,
          };
        case 'NoFootnotesOnSubjects':
          return {
            message: `${
              warning.totalSubjects === 1
                ? '1 data file does not have any footnotes'
                : `${warning.totalSubjects} data files don't have any footnotes`
            }`,
            link: generatePath(
              releaseFootnotesRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'NoMethodology':
          return {
            message:
              'An in-EES methodology page has not been linked to this publication',
            link: generatePath(publicationMethodologiesRoute.fullPath, {
              publicationId: releaseVersion.publicationId,
            }),
          };
        case 'NoNextReleaseDate':
          return {
            message: 'No next expected release date has been added',
            link: generatePath(releaseStatusRoute.fullPath, releaseRouteParams),
          };
        case 'NoFeaturedTables':
          return {
            message: 'No data blocks have been saved as featured tables',
            link: generatePath(
              releaseDataBlocksRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'NoPublicPreReleaseAccessList':
          return {
            message: 'A public pre-release access list has not been created',
            link: `${generatePath(
              releasePreReleaseAccessRoute.fullPath,
              releaseRouteParams,
            )}#${releasePreReleaseAccessPageTabs.publicAccessList.id}`,
          };
        case 'UnresolvedComments':
          return {
            message: 'The content has unresolved comments',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        case 'MissingUpdatedApiDataSet':
          return {
            message:
              'Public API data sets associated with this publication have not been updated as part of this release. This may create breaking changes and be confusing for end users. Please set up new versions of API data sets where appropriate',
            link: apiDataSetsTabRoute,
          };
        case 'ReleaseSummarySectionContainsHtmlBlock':
          return {
            message:
              'A summary text block has been added, note that this functionality will be removed as part of the release page redesign (although legacy support for published releases will be in place)',
            link: generatePath(
              releaseContentRoute.fullPath,
              releaseRouteParams,
            ),
          };
        default:
          // Show warning code, even if there is no mapping,
          // as this is better than having invisible warnings.
          return {
            message: (warning as ReleaseVersionChecklistWarning).code,
          };
      }
    });
  }, [
    warnings,
    releaseVersion.publicationId,
    releaseRouteParams,
    apiDataSetsTabRoute,
  ]);

  return (
    <div className="govuk-!-width-two-thirds">
      <LoadingSpinner loading={isLoading}>
        <RolloverChecklistSummary releaseVersion={releaseVersion} />

        {allErrors.length === 0 && warnings.length === 0 && (
          <InsetText variant="success" testId="releaseChecklist-success">
            <h3 className="govuk-heading-m">All checks passed</h3>

            <p>No issues to resolve. This release can be published.</p>
          </InsetText>
        )}

        {errorDetails.length > 0 && (
          <InsetText variant="error" testId="releaseChecklist-errors">
            <h3 className="govuk-heading-m">Errors</h3>

            <p>
              <strong>
                {`${errorDetails.length} ${
                  errorDetails.length === 1 ? 'issue' : 'issues'
                }`}
              </strong>{' '}
              that must be resolved before this release can be published
              {hasRolloverErrors && ', as well as the rollover actions above'}.
            </p>

            <ul>
              {errorDetails.map(error => (
                <li key={`${error.message}${error.link}`}>
                  {error.link ? (
                    <Link to={error.link} unvisited>
                      {error.message}
                    </Link>
                  ) : (
                    error.message
                  )}
                </li>
              ))}
            </ul>
          </InsetText>
        )}

        {warningDetails.length > 0 && (
          <InsetText variant="warning" testId="releaseChecklist-warnings">
            <h3 className="govuk-heading-m">Warnings</h3>

            <p>
              <strong>
                {`${warningDetails.length} ${
                  warningDetails.length === 1 ? 'thing' : 'things'
                }`}
              </strong>{' '}
              you may have forgotten, but do not need to resolve to publish this
              release.
            </p>

            <ul>
              {warningDetails.map(warning => (
                <li key={`${warning.message}${warning.link}`}>
                  {warning.link ? (
                    <Link to={warning.link} unvisited>
                      {warning.message}
                    </Link>
                  ) : (
                    warning.message
                  )}
                </li>
              ))}
            </ul>
          </InsetText>
        )}
      </LoadingSpinner>
    </div>
  );
};

export default ReleaseStatusChecklist;
