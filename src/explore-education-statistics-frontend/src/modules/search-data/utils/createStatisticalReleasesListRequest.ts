import { releaseTypes as statisticsReleaseTypes } from '@common/services/types/releaseType';
import getAsArray from '@common/utils/getAsArray';
import getFirst from '@common/utils/getFirst';
import parseNumber from '@common/utils/number/parseNumber';
import typedKeys from '@common/utils/object/typedKeys';
import isOneOf from '@common/utils/type-guards/isOneOf';
import { searchDataSortOptions } from '@frontend/modules/search-data/utils/searchDataSortOptions';
import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import { AzurePublicationListRequest } from '@frontend/services/azurePublicationService';

/**
 * Create the raw search params sent to the statistical releases search API routes.
 * The OData filter is built from these server-side, in the API routes.
 */
export function createStatisticalReleasesSuggestRequest(
  query: SearchDataPageQuery,
  searchTerm: string,
): AzurePublicationListRequest {
  const { organisationIds, releaseTypes, sortBy, themeIds } =
    getParamsFromQuery(query);

  return {
    organisationIds,
    page: parseNumber(query.page) ?? 1,
    releaseTypes,
    search: searchTerm,
    sortBy,
    themeIds,
  };
}

export default function createStatisticalReleasesListRequest(
  query: SearchDataPageQuery,
): AzurePublicationListRequest {
  const {
    organisationIds,
    releaseTypes,
    search: searchParam,
    sortBy,
    themeIds,
  } = getParamsFromQuery(query);

  const minSearchCharacters = 3;
  const search =
    searchParam && searchParam.length >= minSearchCharacters ? searchParam : '';

  return {
    organisationIds,
    page: parseNumber(query.page) ?? 1,
    releaseTypes,
    search,
    sortBy,
    themeIds,
  };
}

export function getParamsFromQuery(query: SearchDataPageQuery) {
  const releaseTypesArray = getAsArray(query.releaseType) ?? [];

  const allowedReleaseTypes = typedKeys(statisticsReleaseTypes);
  const validReleaseTypes = releaseTypesArray.filter(type =>
    isOneOf(type, allowedReleaseTypes),
  );

  return {
    page: getFirst(query.page),
    organisationIds: getAsArray(query.organisationId),
    releaseTypes: validReleaseTypes.length > 0 ? validReleaseTypes : undefined,
    search: getFirst(query.search),
    sortBy:
      query.sortBy && isOneOf(query.sortBy, searchDataSortOptions)
        ? query.sortBy
        : 'newest',
    themeIds: getAsArray(query.themeId),
  };
}
