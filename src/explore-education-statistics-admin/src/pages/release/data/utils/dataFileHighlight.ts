import releaseDataPageTabs from '@admin/pages/release/data/utils/releaseDataPageTabs';
import { releaseDataRoute } from '@admin/routes/releaseRoutes';
import { generatePath } from 'react-router';

export const highlightDataFileQueryParam = 'highlightDataFile';

export function getDataFileRowId(dataFileId: string): string {
  return `data-file-row-${dataFileId}`;
}

export function getHighlightDataFilesLink({
  publicationId,
  releaseVersionId,
  dataFileIds,
}: {
  publicationId: string;
  releaseVersionId: string;
  dataFileIds: string[];
}): string {
  const path = generatePath(releaseDataRoute.fullPath, {
    publicationId,
    releaseVersionId,
  });

  return `${path}?${highlightDataFileQueryParam}=${dataFileIds.join(',')}#${releaseDataPageTabs.dataUploads.id}`;
}
