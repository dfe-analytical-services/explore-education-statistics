import Link from '@admin/components/Link';
import ImporterStatus from '@admin/pages/release/data/components/ImporterStatus';
import { getDataFileRowId } from '@admin/pages/release/data/utils/dataFileHighlight';
import { releaseDataFileReplaceRoute } from '@admin/routes/releaseRoutes';
import dataFileReplacementQueries from '@admin/queries/dataFileReplacementQueries';
import releaseDataFileQueries from '@admin/queries/releaseDataFileQueries';
import {
  DataFile,
  DataFileImportStatus,
} from '@admin/services/releaseDataFileService';
import dataReplacementService from '@admin/services/dataReplacementService';
import ButtonGroup from '@common/components/ButtonGroup';
import ButtonText from '@common/components/ButtonText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import Tag from '@common/components/Tag';
import VisuallyHidden from '@common/components/VisuallyHidden';
import React from 'react';
import { generatePath } from 'react-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import styles from '@admin/pages/release/data/components/data-uploads/DataFilesTable.module.scss';
import DataFileReplacementCancelModal from './DataFileReplacementCancelModal';

interface Props {
  dataFile: DataFile;
  publicationId: string;
  releaseVersionId: string;
  onCancelReplacement: () => void;
  onConfirmReplacement: () => void;
}

export default function DataFileReplacementTableRow({
  dataFile,
  publicationId,
  releaseVersionId,
  onCancelReplacement,
  onConfirmReplacement,
}: Props) {
  const queryClient = useQueryClient();

  const { data: replacementDataFile, isLoading } = useQuery({
    ...releaseDataFileQueries.getDataFile(
      releaseVersionId,
      dataFile.replacedByDataFileId ?? '',
    ),
    initialData: dataFile.replacedByDataFile,
  });

  const { data: plan } = useQuery({
    ...dataFileReplacementQueries.getReplacementPlan(
      releaseVersionId,
      dataFile.id,
      dataFile.replacedByDataFileId ?? '',
    ),
    // A replacement plan can only be produced once the replacement file has
    // finished importing.
    enabled: replacementDataFile?.status === 'COMPLETE',
  });

  const handleStatusChange = async (
    _: DataFile,
    replacementImportStatus: DataFileImportStatus,
  ) => {
    if (replacementImportStatus.status !== 'COMPLETE') {
      return;
    }

    await Promise.all([
      // Refresh the replacement file so its status becomes COMPLETE, which in
      // turn enables the replacement plan query above.
      queryClient.invalidateQueries({
        queryKey: releaseDataFileQueries.getDataFile(
          releaseVersionId,
          dataFile.replacedByDataFileId ?? '',
        ).queryKey,
      }),
      // Refresh the main data file list too
      queryClient.invalidateQueries({
        queryKey: releaseDataFileQueries.list(releaseVersionId).queryKey,
      }),
    ]);
  };

  if (!replacementDataFile) {
    return (
      <tr id={getDataFileRowId(dataFile.id)} key={dataFile.title}>
        <td colSpan={4}>
          <LoadingSpinner loading={isLoading} />
        </td>
      </tr>
    );
  }

  return (
    <tr id={getDataFileRowId(dataFile.id)} key={dataFile.title}>
      <td data-testid="Title" className={styles.title}>
        {dataFile.title}
      </td>
      <td data-testid="Size" className={styles.fileSize}>
        {dataFile.fileSize.size.toLocaleString()} {dataFile.fileSize.unit}
      </td>
      <td data-testid="Status">
        {plan ? (
          <>
            {plan?.valid ? (
              <Tag colour="green">Ready</Tag>
            ) : (
              <Tag colour="red">Error</Tag>
            )}
          </>
        ) : (
          <ImporterStatus
            className={styles.fileStatus}
            dataFile={replacementDataFile}
            hideErrors
            releaseVersionId={releaseVersionId}
            onStatusChange={handleStatusChange}
          />
        )}
      </td>
      <td data-testid="Actions">
        <ButtonGroup className={styles.actions}>
          <Link
            to={generatePath(releaseDataFileReplaceRoute.fullPath, {
              publicationId,
              releaseVersionId,
              fileId: dataFile.id,
            })}
          >
            View details
            <VisuallyHidden>{` for ${dataFile.title}`}</VisuallyHidden>
          </Link>
          <>
            {replacementDataFile.status === 'COMPLETE' && (
              <DataFileReplacementCancelModal
                dataFileTitle={dataFile.title}
                releaseVersionId={releaseVersionId}
                replacementDataFileId={replacementDataFile.id}
                onCancelReplacement={onCancelReplacement}
              />
            )}
            {plan?.valid && (
              <ButtonText
                onClick={async () => {
                  await dataReplacementService.replaceData(releaseVersionId, [
                    dataFile.id,
                  ]);

                  onConfirmReplacement();
                }}
              >
                Confirm replacement
                <VisuallyHidden>{` for ${dataFile.title}`}</VisuallyHidden>
              </ButtonText>
            )}
          </>
        </ButtonGroup>
      </td>
    </tr>
  );
}
