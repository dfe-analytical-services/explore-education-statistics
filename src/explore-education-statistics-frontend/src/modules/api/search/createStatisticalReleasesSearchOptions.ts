import { odata } from '@azure/search-documents';
import {
  AzureSearchOptions,
  getAzureOrderBy,
  parseGuidArray,
  parsePage,
  parsePageSize,
  parseReleaseTypes,
} from '@frontend/modules/api/search/searchOptionsUtils';
import getValidSortBy from '@frontend/modules/search-data/utils/getValidSortBy';
import { AzurePublicationListRequest } from '@frontend/services/azurePublicationService';

/**
 * Build the Azure search options (including the OData filter)
 * from the raw search params posted by the client.
 */
export default function createStatisticalReleasesSearchOptions(
  request: AzurePublicationListRequest = {},
): AzureSearchOptions {
  const pageSize = parsePageSize(request.pageSize);
  const search =
    typeof request.search === 'string' ? request.search.trim() : '';

  return {
    filter: buildODataFilter({
      organisationIds: parseGuidArray(request.organisationIds),
      releaseTypes: parseReleaseTypes(request.releaseTypes),
      themeIds: parseGuidArray(request.themeIds),
    }),
    orderBy: getAzureOrderBy(getValidSortBy(request.sortBy, search)),
    page: parsePage(request.page, pageSize),
    pageSize,
    search,
  };
}

interface SearchFilters {
  organisationIds?: string[];
  releaseTypes?: string[];
  themeIds?: string[];
}

function buildODataFilter(filters: SearchFilters): string | undefined {
  const conditions: string[] = [];

  if (filters.organisationIds?.length) {
    const joined = filters.organisationIds.join('|');
    conditions.push(
      odata`publishingOrganisationIds/any(g: search.in(g, ${joined}, '|'))`,
    );
  }

  if (filters.releaseTypes?.length) {
    const joined = filters.releaseTypes.join('|');
    conditions.push(odata`search.in(releaseType, ${joined}, '|')`);
  }

  if (filters.themeIds?.length) {
    const joined = filters.themeIds.join('|');
    conditions.push(odata`search.in(themeId, ${joined}, '|')`);
  }

  // Combine everything or return undefined if no filters were provided
  return conditions.length > 0 ? conditions.join(' and ') : undefined;
}
