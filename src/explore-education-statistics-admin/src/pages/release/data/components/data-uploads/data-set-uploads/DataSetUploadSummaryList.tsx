import { DataSetUpload } from '@admin/services/releaseDataFileService';
import FormattedDate from '@common/components/FormattedDate';
import SummaryList from '@common/components/SummaryList';
import SummaryListItem from '@common/components/SummaryListItem';
import Tag from '@common/components/Tag';
import React from 'react';
import ButtonText from '@common/components/ButtonText';
import downloadTemporaryReleaseFileSecurely from '@admin/pages/release/data/components/utils/downloadTemporaryReleaseFileSecurely';
import ApiCompatibilityTag from '@admin/pages/release/data/components/ApiCompatibilityTag';
import {
  getDataSetUploadScreeningStatusColour,
  getDataSetUploadScreeningStatusLabel,
} from './ScreenerStatus';

interface Props {
  releaseVersionId: string;
  dataSetUpload: DataSetUpload;
}

export default function DataSetUploadSummaryList({
  releaseVersionId,
  dataSetUpload,
}: Props) {
  const uploadedByUrl = `mailto:${dataSetUpload.uploadedBy}`;

  const { screeningStatus } = dataSetUpload;
  const isScreening = screeningStatus === 'Screening';

  const renderScreeningTag = () => (
    <Tag colour={getDataSetUploadScreeningStatusColour(screeningStatus)}>
      {getDataSetUploadScreeningStatusLabel(screeningStatus)}
    </Tag>
  );

  return (
    <SummaryList testId="Data file details">
      <SummaryListItem term="Title">
        {dataSetUpload.dataSetTitle}
      </SummaryListItem>
      <SummaryListItem term="Data file">
        <ButtonText
          className="dfe-word-break--break-word"
          onClick={() =>
            downloadTemporaryReleaseFileSecurely({
              releaseVersionId,
              dataSetUploadId: dataSetUpload.id,
              fileName: dataSetUpload.dataFileName,
              fileType: 'data',
            })
          }
        >
          {dataSetUpload.dataFileName}
        </ButtonText>
      </SummaryListItem>
      <SummaryListItem term="Meta file">
        <ButtonText
          className="dfe-word-break--break-word"
          onClick={() =>
            downloadTemporaryReleaseFileSecurely({
              releaseVersionId,
              dataSetUploadId: dataSetUpload.id,
              fileName: dataSetUpload.metaFileName,
              fileType: 'metadata',
            })
          }
        >
          {dataSetUpload.metaFileName}
        </ButtonText>
      </SummaryListItem>
      <SummaryListItem term="Size">
        {dataSetUpload.dataFileSize}
      </SummaryListItem>
      <SummaryListItem term="Status">{renderScreeningTag()}</SummaryListItem>
      <SummaryListItem term="Uploaded by">
        <a href={uploadedByUrl}>{dataSetUpload.uploadedBy}</a>
      </SummaryListItem>
      <SummaryListItem term="Date uploaded">
        <FormattedDate format="d MMMM yyyy, HH:mm">
          {dataSetUpload.created}
        </FormattedDate>
      </SummaryListItem>
      <SummaryListItem term="API compatible">
        {isScreening ? (
          renderScreeningTag()
        ) : (
          <ApiCompatibilityTag
            isCompatible={dataSetUpload.publicApiCompatible}
          />
        )}
      </SummaryListItem>
      {dataSetUpload.dataStorageVersion === 'ParquetV1' && (
        <SummaryListItem term="Data storage">Parquet</SummaryListItem>
      )}
    </SummaryList>
  );
}
