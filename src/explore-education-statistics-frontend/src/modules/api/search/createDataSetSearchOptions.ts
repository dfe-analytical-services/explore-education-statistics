import { odata } from '@azure/search-documents';
import { geographicLevelCodesMap } from '@common/utils/locationLevelsMap';
import typedKeys from '@common/utils/object/typedKeys';
import {
  AzureSearchOptions,
  getAzureOrderBy,
  parseAllowedValues,
  parseGuid,
  parseGuidArray,
  parsePage,
  parsePageSize,
  parseReleaseTypes,
} from '@frontend/modules/api/search/searchOptionsUtils';
import getValidSortBy from '@frontend/modules/search-data/utils/getValidSortBy';
import { AzureDataSetListRequest } from '@frontend/services/azureDataSetService';

const geographicLevelCodes = typedKeys(geographicLevelCodesMap);

/**
 * Build the Azure search options (including the OData filter)
 * from the raw search params posted by the client.
 */
export default function createDataSetSearchOptions(
  request: AzureDataSetListRequest = {},
): AzureSearchOptions {
  const pageSize = parsePageSize(request.pageSize);
  const search =
    typeof request.search === 'string' ? request.search.trim() : '';

  return {
    filter: buildODataFilter({
      api: request.dataSetType === 'api',
      geographicLevels: parseAllowedValues(
        request.geographicLevels,
        geographicLevelCodes,
      ),
      latestOnly: request.latestOnly !== false,
      organisationIds: parseGuidArray(request.organisationIds),
      publicationIds: parseGuidArray(request.publicationIds),
      releaseTypes: parseReleaseTypes(request.releaseTypes),
      releaseVersionId: parseGuid(request.releaseVersionId),
      themeIds: parseGuidArray(request.themeIds),
    }),
    orderBy: getAzureOrderBy(getValidSortBy(request.sortBy, search)),
    page: parsePage(request.page, pageSize),
    pageSize,
    search,
  };
}

interface SearchFilters {
  api: boolean;
  geographicLevels?: string[];
  latestOnly: boolean;
  organisationIds?: string[];
  publicationIds?: string[];
  releaseTypes?: string[];
  releaseVersionId?: string;
  themeIds?: string[];
}

function buildODataFilter(filters: SearchFilters): string | undefined {
  const conditions: string[] = [];
  const themeAndPubConditions: string[] = [];

  // Filtering by a specific release version should return its data sets
  // even if it isn't the latest release or its publication has been superseded.
  const isFilteredByRelease = !!filters.releaseVersionId;

  if (filters.releaseVersionId) {
    conditions.push(odata`releaseVersionId eq ${filters.releaseVersionId}`);
  }

  if (filters.themeIds?.length) {
    const joined = filters.themeIds.join('|');
    themeAndPubConditions.push(odata`search.in(themeId, ${joined}, '|')`);
  }

  if (filters.publicationIds?.length) {
    const joined = filters.publicationIds.join('|');
    themeAndPubConditions.push(odata`search.in(publicationId, ${joined}, '|')`);
  }

  if (themeAndPubConditions.length > 0) {
    // If both theme and publication ids, we want to match either, so join them with 'or' and wrap in parentheses.
    // If only one exists, just use it as is.
    const combinedGroup =
      themeAndPubConditions.length > 1
        ? `(${themeAndPubConditions.join(' or ')})`
        : themeAndPubConditions[0];

    conditions.push(combinedGroup);
  } else if (!isFilteredByRelease) {
    // If no publication or theme ids are provided, only include non-superseded data sets.
    conditions.push(odata`isSuperseded eq false`);
  }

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

  if (filters.geographicLevels?.length) {
    const joined = filters.geographicLevels.join('|');
    conditions.push(
      odata`geographicLevelDetails/any(g: search.in(g/code, ${joined}, '|'))`,
    );
  }

  if (filters.latestOnly && !isFilteredByRelease) {
    conditions.push(odata`latestData eq true`);
  }

  if (filters.api) {
    // "ne" stands for "not equal".
    conditions.push(`api/id ne null and api/id ne ''`);
  }

  // Combine everything or return undefined if no filters were provided
  return conditions.length > 0 ? conditions.join(' and ') : undefined;
}
