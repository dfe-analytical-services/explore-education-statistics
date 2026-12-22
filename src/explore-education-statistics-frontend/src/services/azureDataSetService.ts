import { frontendApi } from '@common/services/api';
import { ReleaseType } from '@common/services/types/releaseType';
import { GeographicLevelCode } from '@common/utils/locationLevelsMap';
import { SearchDataSortOption } from '@frontend/modules/search-data/utils/searchDataSortOptions';
import {
  DataSetFileApi,
  DataSetFileSummary,
  DataSetType,
} from '@frontend/services/dataSetFileService';
import { PaginatedList } from '@common/services/types/pagination';

export interface AzureDataSetIndexItem {
  '@search.score': string;
  dataSetFileId: string;
  fileId: string;
  filename: string;
  fileExtension: string;
  fileSize: string;
  title: string;
  content: string;
  themeId: string;
  themeTitle: string;
  publicationId: string;
  publicationSlug: string;
  publicationTitle: string;
  publishingOrganisationIds: string[];
  publishingOrganisationTitles: string[];
  releaseId: string;
  releaseTitle: string;
  releaseSlug: string;
  releaseVersionId: string;
  latestData: boolean;
  isSuperseded: boolean;
  published: string;
  lastUpdated: string;
  api: DataSetFileApi;
  numDataFileRows: number;
  geographicLevelDetails: AzureGeographicLevel[];
  indicators: string[];
  filters: string[];
  releaseType: string;
  timePeriodRange: {
    from: string;
    to: string;
  };
}

export interface AzureGeographicLevel {
  code: GeographicLevelCode;
  label: string;
  csvOnly: boolean;
}

/**
 * Raw search params sent to the data set search API routes.
 * The API routes build the Azure OData filter and ordering from these.
 */
export interface AzureDataSetListRequest {
  dataSetType?: DataSetType;
  geographicLevels?: GeographicLevelCode[];
  latestOnly?: boolean;
  organisationIds?: string[];
  page?: number;
  pageSize?: number;
  publicationIds?: string[];
  releaseTypes?: ReleaseType[];
  releaseVersionId?: string;
  search?: string;
  sortBy?: SearchDataSortOption;
  themeIds?: string[];
}

export interface AzureDataSetSuggestResult {
  highlightedMatch: string;
  dataSetFileId: string;
  summary: string;
  title: string;
}

const azureDataSetService = {
  async listDataSets(
    params: AzureDataSetListRequest,
  ): Promise<PaginatedList<DataSetFileSummary>> {
    return frontendApi.post(`/search-datasets`, { searchOptions: params });
  },
  async suggestDatasets(
    params: AzureDataSetListRequest,
  ): Promise<AzureDataSetSuggestResult[]> {
    return frontendApi.post(`/suggest-datasets`, { searchOptions: params });
  },
};

export default azureDataSetService;
