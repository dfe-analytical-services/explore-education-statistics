import { PublicationListSummary } from '@common/services/publicationService';
import { PaginatedList } from '@common/services/types/pagination';
import { ReleaseType } from '@common/services/types/releaseType';
import { frontendApi } from '@common/services/api';
import { SearchDataSortOption } from '@frontend/modules/search-data/utils/searchDataSortOptions';

export interface AzurePublicationSearchResult {
  '@search.score': string;
  content: string;
  releaseSlug: string;
  releaseType: string;
  releaseVersionId: string;
  publicationId: string;
  publicationSlug: string;
  publishingOrganisationIds: string[];
  publishingOrganisationTitles: string[];
  published: Date;
  releaseId: string;
  summary: string;
  themeId: string;
  themeTitle: string;
  title: string;
  typeBoost: string;
  metadata_storage_last_modified: Date;
  metadata_storage_name: string;
}

export interface AzurePublicationSuggestResult {
  highlightedMatch: string;
  releaseSlug: string;
  publicationSlug: string;
  summary: string;
  title: string;
}

/**
 * Raw search params sent to the statistical releases search API routes.
 * The API routes build the Azure OData filter and ordering from these.
 */
export interface AzurePublicationListRequest {
  organisationIds?: string[];
  page?: number;
  pageSize?: number;
  releaseTypes?: ReleaseType[];
  search?: string;
  sortBy?: SearchDataSortOption;
  themeIds?: string[];
}

const azurePublicationService = {
  async suggestPublications(
    params: AzurePublicationListRequest,
  ): Promise<AzurePublicationSuggestResult[]> {
    return frontendApi.post(`/suggest-publications`, { searchOptions: params });
  },
  async listStatisticalReleases(
    params: AzurePublicationListRequest & { latestReleases?: boolean },
  ): Promise<PaginatedList<PublicationListSummary>> {
    return frontendApi.post(`/search-statistical-releases`, {
      searchOptions: params,
    });
  },
};

export default azurePublicationService;
