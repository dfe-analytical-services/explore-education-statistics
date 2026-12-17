import { PublicationListSummary } from '@common/services/publicationService';
import { PaginatedList } from '@common/services/types/pagination';
import { SortDirection } from '@common/services/types/sort';
import { frontendApi } from '@common/services/api';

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

export type AzureOrderByParam =
  | 'published asc, title asc'
  | 'published desc, title asc'
  | 'title asc, published desc'
  | undefined;

export interface AzurePublicationListRequest {
  filter?: string;
  orderBy?: AzureOrderByParam;
  page?: number;
  pageSize?: number;
  releaseType?: string;
  search?: string;
  sortDirection?: SortDirection;
  themeId?: string;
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
