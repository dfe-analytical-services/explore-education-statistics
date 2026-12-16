import releaseDataFileService from '@admin/services/releaseDataFileService';
import ButtonText from '@common/components/ButtonText';
import ModalConfirm from '@common/components/ModalConfirm';
import VisuallyHidden from '@common/components/VisuallyHidden';
import React from 'react';

interface Props {
  dataFileId: string;
  dataFileTitle: string;
  releaseVersionId: string;
  onConfirm: () => Promise<void>;
}

export default function DataFileKeepUnchangedModal({
  dataFileId,
  dataFileTitle,
  releaseVersionId,
  onConfirm,
}: Props) {
  return (
    <ModalConfirm
      title="Confirm this data set remains unchanged"
      triggerButton={
        <ButtonText>
          Keep data unchanged
          <VisuallyHidden>{` for ${dataFileTitle}`}</VisuallyHidden>
        </ButtonText>
      }
      onConfirm={async () => {
        await releaseDataFileService.confirmDataFileUnchanged(
          releaseVersionId,
          dataFileId,
        );
        await onConfirm();
      }}
    >
      <p>
        Any data blocks or footnotes that only use this data file will also be
        kept unchanged.
      </p>
      <p>
        Footnotes that also use another data file still to be reviewed will need
        reviewing once that data file has been updated or kept unchanged.
      </p>
    </ModalConfirm>
  );
}
