import Link from '@admin/components/Link';
import RolloverActionBanner from '@admin/components/RolloverActionBanner';
import { useReleaseVersionContext } from '@admin/pages/release/contexts/ReleaseVersionContext';
import releaseDataPageTabs from '@admin/pages/release/data/utils/releaseDataPageTabs';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import { releaseDataRoute } from '@admin/routes/releaseRoutes';
import {
  RolloverDependentsReviewSummary,
  RolloverReviewSummary,
} from '@admin/services/releaseVersionService';
import { useQuery } from '@tanstack/react-query';
import React from 'react';
import { generatePath } from 'react-router';

export type RolloverReviewBannerTab =
  'dataUploads' | 'dataBlocks' | 'footnotes';

interface DependentsTabConfig {
  getDependents: (
    summary: RolloverReviewSummary,
  ) => RolloverDependentsReviewSummary;
  singular: string;
  plural: string;
}

const dependentsTabConfigs: Record<
  Exclude<RolloverReviewBannerTab, 'dataUploads'>,
  DependentsTabConfig
> = {
  dataBlocks: {
    getDependents: summary => summary.dataBlocks,
    singular: 'data block',
    plural: 'data blocks',
  },
  footnotes: {
    getDependents: summary => summary.footnotes,
    singular: 'footnote',
    plural: 'footnotes',
  },
};

function formatCount(count: number, singular: string, plural: string): string {
  return `${count} ${count === 1 ? singular : plural}`;
}

interface Props {
  tab: RolloverReviewBannerTab;
}

/**
 * Tells the user what on this tab still needs reviewing after a rollover.
 * Renders nothing for a release that isn't a rollover, or once nothing on the
 * tab needs a person to act.
 */
export default function RolloverReviewBanner({ tab }: Props) {
  const { releaseVersion } = useReleaseVersionContext();
  const sourceReleaseLabel = releaseVersion.rolloverSourceReleaseLabel;

  const { data: summary } = useQuery({
    ...releaseVersionQueries.getRolloverReviewSummary(releaseVersion.id),
    enabled: !!sourceReleaseLabel,
  });

  if (!sourceReleaseLabel || !summary) {
    return null;
  }

  if (tab === 'dataUploads') {
    if (summary.dataFilesNeedingReview === 0) {
      return null;
    }

    return (
      <RolloverActionBanner>
        <li>
          {formatCount(
            summary.dataFilesNeedingReview,
            'unchanged data file',
            'unchanged data files',
          )}{' '}
          copied from {sourceReleaseLabel}, please replace with the latest data
        </li>
      </RolloverActionBanner>
    );
  }

  const { getDependents, singular, plural } = dependentsTabConfigs[tab];
  const dependents = getDependents(summary);

  if (dependents.awaitingDataFile === 0 && dependents.readyToValidate === 0) {
    return null;
  }

  return (
    <RolloverActionBanner>
      {dependents.awaitingDataFile > 0 && (
        <li>
          <Link
            to={`${generatePath(releaseDataRoute.fullPath, {
              publicationId: releaseVersion.publicationId,
              releaseVersionId: releaseVersion.id,
            })}#${releaseDataPageTabs.dataUploads.id}`}
          >
            {formatCount(
              dependents.dataFilesAwaited,
              'unchanged data file',
              'unchanged data files',
            )}{' '}
            copied from {sourceReleaseLabel}, please validate before updating{' '}
            {formatCount(dependents.awaitingDataFile, singular, plural)}
          </Link>
        </li>
      )}
      {dependents.readyToValidate > 0 && (
        <li>
          {formatCount(dependents.readyToValidate, singular, plural)} unchanged
          from rollover, please check highlighted {plural}
        </li>
      )}
    </RolloverActionBanner>
  );
}
