import Link from '@admin/components/Link';
import DataBlockDeletePlanModal from '@admin/pages/release/datablocks/components/DataBlockDeletePlanModal';
import { getHighlightDataFilesLink } from '@admin/pages/release/data/utils/dataFileHighlight';
import { ReleaseDataBlockSummary } from '@admin/services/dataBlockService';
import React from 'react';

interface Props {
  canUpdateRelease: boolean;
  dataBlock: ReleaseDataBlockSummary;
  editLink: string;
  publicationId: string;
  releaseVersionId: string;
  onDeleteConfirm: () => void;
}

export default function DataBlockActions({
  canUpdateRelease,
  dataBlock,
  editLink,
  publicationId,
  releaseVersionId,
  onDeleteConfirm,
}: Props) {
  if (dataBlock.rolloverStatus?.status === 'DataFilePending') {
    return (
      <Link
        className="govuk-!-margin-bottom-0"
        unvisited
        to={getHighlightDataFilesLink({
          publicationId,
          releaseVersionId,
          dataFileIds: dataBlock.rolloverStatus.pendingDataFileIds,
        })}
      >
        Validate data file
      </Link>
    );
  }

  return (
    <>
      <Link
        className="govuk-!-margin-bottom-0"
        unvisited
        data-testid={`Edit data block ${dataBlock.name}`}
        to={editLink}
      >
        {canUpdateRelease ? 'Edit block' : 'View block'}
      </Link>
      {canUpdateRelease && (
        <DataBlockDeletePlanModal
          releaseVersionId={releaseVersionId}
          dataBlockVersionId={dataBlock.id}
          onConfirm={onDeleteConfirm}
        />
      )}
    </>
  );
}
