import DataUploadsPermissions from '@admin/pages/release/data/types/dataUploadsPermissions';
import { useAuthContext } from '@admin/contexts/AuthContext';
import useRolloverHighlight from '@admin/hooks/useRolloverHighlight';
import {
  getDataFileRowId,
  highlightDataFileQueryParam,
} from '@admin/pages/release/data/utils/dataFileHighlight';
import RolloverReviewBanner from '@admin/pages/release/components/RolloverReviewBanner';
import releaseDataFileQueries from '@admin/queries/releaseDataFileQueries';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import dataReplacementService from '@admin/services/dataReplacementService';
import permissionService from '@admin/services/permissionService';
import releaseDataFileService, {
  DataFile,
  DataFileImportStatus,
  DataSetUpload,
} from '@admin/services/releaseDataFileService';
import DataFileReplacementTable from '@admin/pages/release/data/components/data-uploads/data-file-replacements/DataFileReplacementTable';
import Button from '@common/components/Button';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import WarningMessage from '@common/components/WarningMessage';
import useToggle from '@common/hooks/useToggle';
import { useQuery, useQueryClient, Updater } from '@tanstack/react-query';
import React, { useCallback, useMemo } from 'react';
import apiDataSetQueries from '@admin/queries/apiDataSetQueries';
import { ApiUploadStatusValue } from './data-files/ApiUploadStatus';
import DataFilesTable from './DataFilesTable';
import DataUploadsGuidance from './DataUploadsGuidance';
import DataFileUploadForm from './DataFileUploadForm';
import DataFilesReorderableList from './DataFilesReorderableList';

interface Props {
  publicationId: string;
  releaseVersionId: string;
  canUpdateRelease: boolean;
}

export default function ReleaseDataUploadsSection({
  publicationId,
  releaseVersionId,
  canUpdateRelease,
}: Props) {
  const [isReordering, toggleReordering] = useToggle(false);

  const { user } = useAuthContext();

  const permissions = useMemo<DataUploadsPermissions>(
    () => ({
      canUpdateRelease,
      canOverrideScreenerResult: user?.permissions.isBauUser ?? false,
      canManagePublicApiDataSets:
        user?.permissions.canManagePublicApiDataSets ?? false,
    }),
    [canUpdateRelease, user],
  );

  // Pre-import uploads include screening and awaiting-import states.
  // Import-stage files include running, completed and unsuccessful imports.
  const queryClient = useQueryClient();

  const {
    data: importStageDataFiles = [],
    isError: dataFilesError,
    isLoading,
    refetch: refetchDataFiles,
  } = useQuery(releaseDataFileQueries.list(releaseVersionId));
  const {
    data: preImportDataSetUploads = [],
    isError: dataSetUploadsError,
    isLoading: isLoadingUploads,
    refetch: refetchDataSetUploads,
  } = useQuery(releaseDataFileQueries.listUploads(releaseVersionId));

  useRolloverHighlight({
    queryParam: highlightDataFileQueryParam,
    getElementId: getDataFileRowId,
    ready: !isLoading && !isLoadingUploads,
  });

  const hasLinkedApiDataFiles = importStageDataFiles.some(
    file => !!file.publicApiDataSetId,
  );

  const { data: apiDataSets = [] } = useQuery({
    ...apiDataSetQueries.list(publicationId),
    enabled: hasLinkedApiDataFiles,
    refetchInterval: 20_000, // 20 seconds
  });

  // Derive a status mapping without changing the DataFile objects.
  const dataFileApiStatuses = useMemo(() => {
    const statuses: Record<string, ApiUploadStatusValue> = {};

    importStageDataFiles.forEach(dataFile => {
      const { publicApiDataSetId, publicApiDataSetVersion } = dataFile;

      if (!publicApiDataSetId || !publicApiDataSetVersion) {
        return;
      }

      const dataSet = apiDataSets.find(item => item.id === publicApiDataSetId);

      const draft = dataSet?.draftVersion;

      if (draft?.version === publicApiDataSetVersion) {
        if (draft.status === 'Draft') {
          statuses[dataFile.id] = 'API READY';
        } else if (
          draft.status === 'Processing' ||
          draft.status === 'Mapping' ||
          draft.status === 'Finalising'
        ) {
          statuses[dataFile.id] = 'API DRAFT';
        }

        return;
      }

      // Previously published versions remain accessible in the API.
      if (
        dataSet?.latestLiveVersion &&
        dataSet.latestLiveVersion.status !== 'Withdrawn'
      ) {
        statuses[dataFile.id] = 'API LIVE';
      }
    });

    return statuses;
  }, [importStageDataFiles, apiDataSets]);

  const newDataSetUploads = useMemo(
    () => preImportDataSetUploads.filter(upload => !upload.replacingFileId),
    [preImportDataSetUploads],
  );

  const replacementDataSetUploads = useMemo(
    () => preImportDataSetUploads.filter(upload => upload.replacingFileId),
    [preImportDataSetUploads],
  );

  const dataFilesWithoutImportedReplacements = useMemo(
    () => importStageDataFiles.filter(dataFile => !dataFile.replacedByDataFile),
    [importStageDataFiles],
  );

  const dataFilesWithImportedReplacements = useMemo(
    () => importStageDataFiles.filter(dataFile => dataFile.replacedByDataFile),
    [importStageDataFiles],
  );

  const dataFilesWithValidReplacements =
    dataFilesWithImportedReplacements.filter(
      originalFile =>
        originalFile.replacedByDataFile?.status === 'COMPLETE' &&
        originalFile.replacedByDataFile?.hasValidReplacementPlan,
    );

  const setAllDataFiles = useCallback(
    (updater: Updater<DataFile[] | undefined, DataFile[] | undefined>) =>
      queryClient.setQueryData(
        releaseDataFileQueries.list(releaseVersionId).queryKey,
        updater,
      ),
    [releaseVersionId, queryClient],
  );
  const setAllDataUploads = useCallback(
    (
      updater: Updater<
        DataSetUpload[] | undefined,
        DataSetUpload[] | undefined
      >,
    ) =>
      queryClient.setQueryData(
        releaseDataFileQueries.listUploads(releaseVersionId).queryKey,
        updater,
      ),
    [releaseVersionId, queryClient],
  );

  const refreshDataFileLists = useCallback(async () => {
    await Promise.all([refetchDataFiles(), refetchDataSetUploads()]);
  }, [refetchDataFiles, refetchDataSetUploads]);

  const handleStatusChange = useCallback(
    async (dataFile: DataFile, importStatus: DataFileImportStatus) => {
      try {
        const dataFilePermissions =
          await permissionService.getDataFilePermissions(
            releaseVersionId,
            dataFile.id,
          );
        setAllDataFiles(currentDataFiles =>
          currentDataFiles?.map(file =>
            file.id !== dataFile.id
              ? file
              : {
                  ...dataFile,
                  rows: importStatus.totalRows,
                  status: importStatus.status,
                  permissions: dataFilePermissions,
                },
          ),
        );
      } catch {
        refetchDataFiles();
      }
    },
    [releaseVersionId, setAllDataFiles, refetchDataFiles],
  );

  const handleImportDataSets = useCallback(
    async (dataSetUploadIds: string[]) => {
      await releaseDataFileService.importDataSets(
        releaseVersionId,
        dataSetUploadIds,
      );

      setAllDataUploads(uploads =>
        uploads?.filter(upload => !dataSetUploadIds.includes(upload.id)),
      );

      await refreshDataFileLists();
    },
    [releaseVersionId, setAllDataUploads, refreshDataFileLists],
  );

  const invalidateRolloverReviewSummary = useCallback(
    () =>
      queryClient.invalidateQueries({
        queryKey:
          releaseVersionQueries.getRolloverReviewSummary(releaseVersionId)
            .queryKey,
      }),
    [queryClient, releaseVersionId],
  );

  const handleDeleteFile = useCallback(
    async (deletedFileId: string) => {
      setAllDataFiles(files =>
        files?.filter(dataFile => dataFile.id !== deletedFileId),
      );

      await invalidateRolloverReviewSummary();
    },
    [invalidateRolloverReviewSummary, setAllDataFiles],
  );

  const handleDeleteUpload = refreshDataFileLists;

  const handleConfirmReordering = useCallback(
    async (nextDataFiles: DataFile[]) => {
      await releaseDataFileService.updateDataFilesOrder(
        releaseVersionId,
        nextDataFiles.map(file => file.id),
      );

      setAllDataFiles(() => nextDataFiles);
      toggleReordering.off();
    },
    [releaseVersionId, setAllDataFiles, toggleReordering],
  );

  const refreshDataFilesAndRolloverReviewSummary = useCallback(async () => {
    await Promise.all([refetchDataFiles(), invalidateRolloverReviewSummary()]);
  }, [invalidateRolloverReviewSummary, refetchDataFiles]);

  const handleConfirmAllReplacements = async () => {
    await dataReplacementService.replaceData(
      releaseVersionId,
      dataFilesWithValidReplacements.map(file => file.id),
    );
    await refreshDataFilesAndRolloverReviewSummary();
  };

  const errorFetchingData = dataFilesError || dataSetUploadsError;

  return (
    <>
      <h2>Add data file to release</h2>

      <DataUploadsGuidance />

      <RolloverReviewBanner tab="dataUploads" />

      {canUpdateRelease ? (
        <DataFileUploadForm
          dataSetFileTitles={dataFilesWithoutImportedReplacements.map(
            file => file.title,
          )}
          releaseVersionId={releaseVersionId}
          onSubmit={refreshDataFileLists}
        />
      ) : (
        <WarningMessage>
          This release has been approved, and can no longer be updated.
        </WarningMessage>
      )}

      <hr className="govuk-!-margin-top-6 govuk-!-margin-bottom-6" />

      <LoadingSpinner loading={isLoading || isLoadingUploads}>
        {(importStageDataFiles.length > 0 ||
          preImportDataSetUploads.length > 0) &&
        !errorFetchingData ? (
          <>
            <h2>Uploaded data files</h2>

            {!isReordering && importStageDataFiles.length > 1 && (
              <div className="dfe-flex dfe-justify-content--space-between">
                <Button onClick={toggleReordering.on} variant="secondary">
                  Reorder data files
                </Button>
                {dataFilesWithValidReplacements.length > 1 && (
                  <Button onClick={handleConfirmAllReplacements}>
                    Confirm all valid replacements
                  </Button>
                )}
              </div>
            )}

            {isReordering ? (
              <DataFilesReorderableList
                dataFiles={importStageDataFiles}
                onCancelReordering={toggleReordering.off}
                onConfirmReordering={handleConfirmReordering}
              />
            ) : (
              <>
                {(dataFilesWithImportedReplacements.length > 0 ||
                  replacementDataSetUploads.length > 0) && (
                  <DataFileReplacementTable
                    permissions={permissions}
                    caption="Data file replacements"
                    dataFiles={dataFilesWithImportedReplacements}
                    dataSetUploads={replacementDataSetUploads}
                    publicationId={publicationId}
                    releaseVersionId={releaseVersionId}
                    testId="Data file replacements table"
                    onCancelReplacement={refetchDataFiles}
                    onConfirmReplacement={
                      refreshDataFilesAndRolloverReviewSummary
                    }
                    onRefreshUploads={refetchDataSetUploads}
                    onDeleteUpload={handleDeleteUpload}
                    onImportDataSets={handleImportDataSets}
                  />
                )}

                {(dataFilesWithoutImportedReplacements.length > 0 ||
                  newDataSetUploads.length > 0) && (
                  <DataFilesTable
                    permissions={permissions}
                    caption="Data files"
                    dataFiles={dataFilesWithoutImportedReplacements}
                    dataFilesApiStatus={dataFileApiStatuses}
                    dataSetUploads={newDataSetUploads}
                    publicationId={publicationId}
                    releaseVersionId={releaseVersionId}
                    testId="Data files table"
                    onDeleteFile={handleDeleteFile}
                    onDeleteUpload={handleDeleteUpload}
                    onImportDataSets={handleImportDataSets}
                    onConfirmDataFileUnchanged={
                      refreshDataFilesAndRolloverReviewSummary
                    }
                    onEditFile={refreshDataFileLists}
                    onReplaceFile={refreshDataFileLists}
                    onRefreshUploads={refetchDataSetUploads}
                    onStatusChange={handleStatusChange}
                  />
                )}
              </>
            )}
          </>
        ) : (
          <>
            {errorFetchingData ? (
              <WarningMessage>Failed to fetch data files.</WarningMessage>
            ) : (
              <InsetText>No data files have been uploaded.</InsetText>
            )}
          </>
        )}
      </LoadingSpinner>
    </>
  );
}
