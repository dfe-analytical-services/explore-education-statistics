import Link from '@admin/components/Link';
import RolloverActionBanner from '@admin/components/RolloverActionBanner';
import releaseDataPageTabs from '@admin/pages/release/data/utils/releaseDataPageTabs';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import {
  releaseContentRoute,
  releaseDataBlocksRoute,
  releaseDataRoute,
  releaseFootnotesRoute,
  ReleaseRouteParams,
} from '@admin/routes/releaseRoutes';
import { ReleaseVersion } from '@admin/services/releaseVersionService';
import formatCount from '@admin/utils/formatCount';
import InsetText from '@common/components/InsetText';
import { useQuery } from '@tanstack/react-query';
import React from 'react';
import { generatePath } from 'react-router';

interface Props {
  releaseVersion: ReleaseVersion;
}

/**
 * The rollover box on the Checklist tab. It stays visible once everything is
 * resolved, as a record of what was done. Renders nothing for a release that
 * isn't a rollover.
 */
export default function RolloverChecklistSummary({ releaseVersion }: Props) {
  const sourceReleaseLabel = releaseVersion.rolloverSourceReleaseLabel;

  const { data: summary } = useQuery({
    ...releaseVersionQueries.getRolloverReviewSummary(releaseVersion.id),
    enabled: !!sourceReleaseLabel,
  });

  if (!sourceReleaseLabel || !summary) {
    return null;
  }

  const { checklist } = summary;

  if (checklist.allResolved) {
    return (
      <InsetText variant="success" testId="rollover-checklist-resolved">
        <h3 className="govuk-heading-m">
          Actions successfully completed for this release rollover from{' '}
          {sourceReleaseLabel}
        </h3>
        <ul className="govuk-list govuk-list--bullet">
          <li>Data files updated</li>
          <li>Data blocks updated</li>
          <li>Footnotes confirmed</li>
          <li>Content sections have text added</li>
        </ul>
      </InsetText>
    );
  }

  const releaseRouteParams: ReleaseRouteParams = {
    releaseVersionId: releaseVersion.id,
    publicationId: releaseVersion.publicationId,
  };

  return (
    <RolloverActionBanner
      title={`Action required for creating a release rollover from ${sourceReleaseLabel}`}
    >
      {checklist.dataFilesNotUpdated > 0 && (
        <li>
          <Link
            to={`${generatePath(releaseDataRoute.fullPath, releaseRouteParams)}#${releaseDataPageTabs.dataUploads.id}`}
          >
            {formatCount(
              checklist.dataFilesNotUpdated,
              'unchanged data file',
              'unchanged data files',
            )}{' '}
            copied from {sourceReleaseLabel}, please replace with latest data
          </Link>
        </li>
      )}
      {checklist.dataBlocksNeedingReview > 0 && (
        <li>
          <Link
            to={generatePath(
              releaseDataBlocksRoute.fullPath,
              releaseRouteParams,
            )}
          >
            {formatCount(
              checklist.dataBlocksNeedingReview,
              'data block requires',
              'data blocks require',
            )}{' '}
            validating, update to include latest data, confirm as unchanged or
            delete
          </Link>
        </li>
      )}
      {checklist.footnotesNeedingReview > 0 && (
        <li>
          <Link
            to={generatePath(
              releaseFootnotesRoute.fullPath,
              releaseRouteParams,
            )}
          >
            {formatCount(
              checklist.footnotesNeedingReview,
              'footnote requires',
              'footnotes require',
            )}{' '}
            validating, please confirm as unchanged, edit or delete
          </Link>
        </li>
      )}
      {checklist.contentSectionsNeedingText > 0 && (
        <li>
          <Link
            to={generatePath(releaseContentRoute.fullPath, releaseRouteParams)}
          >
            {formatCount(
              checklist.contentSectionsNeedingText,
              'section in content has',
              'sections in content have',
            )}{' '}
            empty text blocks, please add text or remove them
          </Link>
        </li>
      )}
    </RolloverActionBanner>
  );
}
