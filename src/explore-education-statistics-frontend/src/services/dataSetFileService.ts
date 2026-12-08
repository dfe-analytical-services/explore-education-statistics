import { Organisation } from '@common/services/types/organisation';
import { ReleaseType } from '@common/services/types/releaseType';
import { contentApi } from '@common/services/api';

export interface DataSetVariable {
  label: string;
  value: string;
}

export interface DataSetCsvPreview {
  headers: string[];
  rows: string[][];
}

export interface DataSetFootnote {
  id: string;
  label: string;
}

export type DataSetFileOrganisation = Pick<Organisation, 'id' | 'title'>;

export interface DataSetFile {
  id: string;
  title: string;
  summary: string;
  file: {
    id: string;
    name: string;
    size: string;
    meta: {
      numDataFileRows: number;
      geographicLevels: string[];
      geographicLevelsCsvOnly: string[];
      timePeriodRange: {
        from: string;
        to: string;
      };
      filters: string[];
      indicators: string[];
    };
    dataCsvPreview: DataSetCsvPreview;
    variables: DataSetVariable[];
    subjectId: string;
  };
  release: {
    id: string;
    isLatestPublishedRelease: boolean;
    isSuperseded: boolean;
    publication: {
      id: string;
      slug: string;
      themeTitle: string;
      title: string;
    };
    publishingOrganisations: DataSetFileOrganisation[];
    published: Date;
    lastUpdated: string;
    slug: string;
    title: string;
    type: ReleaseType;
  };
  footnotes: DataSetFootnote[];
  api?: DataSetFileApi;
}

export interface DataSetFileSummary {
  id: string;
  fileId: string;
  filename: string;
  fileSize: string;
  fileExtension: string;
  title: string;
  content: string;
  theme: {
    id: string;
    title: string;
  };
  publication: {
    id: string;
    title: string;
    slug: string;
  };
  publishingOrganisationTitles?: string[];
  release: {
    id: string;
    title: string;
    slug: string;
  };
  latestData: boolean;
  isSuperseded: boolean;
  published: Date;
  lastUpdated: string;
  api?: DataSetFileApi;
  meta: {
    numDataFileRows: number;
    geographicLevels: string[];
    geographicLevelsCsvOnly: string[];
    timePeriodRange: {
      from: string;
      to: string;
    };
    filters: string[];
    indicators: string[];
  };
}

export interface DataSetFileApi {
  id: string;
  version: string;
}

export type DataSetType = 'all' | 'api';

const dataSetFileService = {
  getDataSetFile(dataSetFileId: string): Promise<DataSetFile> {
    return contentApi.get(`/data-set-files/${dataSetFileId}`);
  },
};
export default dataSetFileService;
