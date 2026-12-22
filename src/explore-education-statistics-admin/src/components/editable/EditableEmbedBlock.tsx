import EditableBlockWrapper from '@admin/components/editable/EditableBlockWrapper';
import { useConfig } from '@admin/contexts/ConfigContext';
import EditableEmbedForm, {
  EditableEmbedFormValues,
} from '@admin/components/editable/EditableEmbedForm';
import Gate from '@common/components/Gate';
import EmbedBlock from '@common/modules/find-statistics/components/EmbedBlock';
import React, { ReactNode } from 'react';
import { EmbedBlock as EmbedBlockType } from '@common/services/types/blocks';
import Modal from '@common/components/Modal';
import useToggle from '@common/hooks/useToggle';

interface Props {
  block: EmbedBlockType;
  editable: boolean;
  editButtonLabel?: ReactNode | string;
  removeButtonLabel?: ReactNode | string;
  visible?: boolean;
  onDelete: () => void;
  onSubmit: (values: EditableEmbedFormValues) => void;
}

const EditableEmbedBlock = ({
  block,
  editable,
  editButtonLabel,
  removeButtonLabel,
  visible = true,
  onDelete,
  onSubmit,
}: Props) => {
  const [showEmbedDashboardForm, toggleEmbedDashboardForm] = useToggle(false);
  const { permittedEmbedUrlDomains = [] } = useConfig();

  // With no permitted domains, no URL would pass validation, so only allow
  // the block to be removed.
  const canEdit = editable && permittedEmbedUrlDomains.length > 0;

  return (
    <>
      <EditableBlockWrapper
        editButtonLabel={editButtonLabel}
        removeButtonLabel={removeButtonLabel}
        onEmbedBlockEdit={canEdit ? toggleEmbedDashboardForm.on : undefined}
        onDelete={editable ? onDelete : undefined}
      >
        <Gate condition={!!visible}>
          <EmbedBlock title={block.title} url={block.url} />
        </Gate>
      </EditableBlockWrapper>

      <Modal
        title="Edit embedded URL"
        open={showEmbedDashboardForm}
        onExit={toggleEmbedDashboardForm.off}
      >
        <EditableEmbedForm
          initialValues={block}
          onCancel={toggleEmbedDashboardForm.off}
          onSubmit={async embedBlock => {
            await onSubmit(embedBlock);
            toggleEmbedDashboardForm.off();
          }}
        />
      </Modal>
    </>
  );
};

export default EditableEmbedBlock;
