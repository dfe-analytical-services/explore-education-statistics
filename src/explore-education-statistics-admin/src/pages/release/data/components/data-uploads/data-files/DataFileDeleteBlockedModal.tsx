import { useTenant } from '@common/contexts/TenantContext';
import ContactEmailLink from '@admin/components/ContactEmailLink';
import Link from '@admin/components/Link';
import { releaseApiDataSetDetailsRoute } from '@admin/routes/releaseRoutes';
import ButtonText from '@common/components/ButtonText';
import Modal from '@common/components/Modal';
import VisuallyHidden from '@common/components/VisuallyHidden';
import React from 'react';
import { generatePath } from 'react-router';

interface Props {
  canManagePublicApiDataSets: boolean;
  dataFileTitle: string;
  publicApiDataSetId: string;
  publicationId: string;
  releaseVersionId: string;
}

/**
 * Shown in place of the delete modal when the data file has an API data set
 * linked to it, which has to be removed before the file can be deleted.
 */
export default function DataFileDeleteBlockedModal({
  canManagePublicApiDataSets,
  dataFileTitle,
  publicApiDataSetId,
  publicationId,
  releaseVersionId,
}: Props) {
  const { service } = useTenant();

  return (
    <Modal
      showClose
      title="Cannot delete files"
      triggerButton={
        <ButtonText variant="warning">
          Delete files
          <VisuallyHidden>{` for ${dataFileTitle}`}</VisuallyHidden>
        </ButtonText>
      }
    >
      {canManagePublicApiDataSets ? (
        <p>
          This data file has an API data set linked to it. Please remove the API
          data set before deleting.
        </p>
      ) : (
        <p>
          This data file has an API data set linked to it. It will need removing
          before the data file can be deleted. You do not have the required role
          to resolve the issue, but you can contact the{' '}
          {service.nameMidSentence} team for support at <ContactEmailLink />.
        </p>
      )}
      <p>
        <Link
          to={generatePath(releaseApiDataSetDetailsRoute.fullPath, {
            publicationId,
            releaseVersionId,
            dataSetId: publicApiDataSetId,
          })}
        >
          Go to API data set
        </Link>
      </p>
    </Modal>
  );
}
