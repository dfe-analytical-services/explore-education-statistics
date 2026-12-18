import { releaseTypes as statisticsReleaseTypes } from '@common/services/types/releaseType';
import getAsArray from '@common/utils/getAsArray';
import getFirst from '@common/utils/getFirst';
import { geographicLevelCodesMap } from '@common/utils/locationLevelsMap';
import parseNumber from '@common/utils/number/parseNumber';
import typedKeys from '@common/utils/object/typedKeys';
import isOneOf from '@common/utils/type-guards/isOneOf';
import { searchDataSortOptions } from '@frontend/modules/search-data/utils/searchDataSortOptions';
import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import { AzureDataSetListRequest } from '@frontend/services/azureDataSetService';
import { DataSetType } from '@frontend/services/dataSetFileService';

/**
 * Create the raw search params sent to the data set search API routes.
 * The OData filter is built from these server-side, in the API routes.
 */
export function createDataSetSuggestRequest(
  query: SearchDataPageQuery,
  searchTerm: string,
): AzureDataSetListRequest {
  return {
    ...getFilterParamsFromQuery(query),
    page: parseNumber(query.page) ?? 1,
    search: searchTerm,
  };
}

export default function createDataSetListRequest(
  query: SearchDataPageQuery,
): AzureDataSetListRequest {
  const { search: searchParam } = getParamsFromQuery(query);

  const minSearchCharacters = 3;
  const search =
    searchParam && searchParam.length >= minSearchCharacters ? searchParam : '';

  return {
    ...getFilterParamsFromQuery(query),
    page: parseNumber(query.page) ?? 1,
    search,
  };
}

function getFilterParamsFromQuery(
  query: SearchDataPageQuery,
): Omit<AzureDataSetListRequest, 'page' | 'pageSize' | 'search'> {
  const {
    dataSetType,
    geographicLevels,
    latestOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    sortBy,
    themeIds,
  } = getParamsFromQuery(query);

  return {
    dataSetType,
    geographicLevels,
    latestOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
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

  const geographicLevelsArray = getAsArray(query.geographicLevel) ?? [];

  const allowedGeographicLevels = typedKeys(geographicLevelCodesMap);
  const validGeographicLevels = geographicLevelsArray.filter(type =>
    isOneOf(type, allowedGeographicLevels),
  );

  return {
    dataSetType: query.dataSetType === 'api' ? 'api' : ('all' as DataSetType),
    geographicLevels:
      validGeographicLevels.length > 0 ? validGeographicLevels : undefined,
    latestOnly: !query.latestOnly || query.latestOnly !== 'false',
    organisationIds: getAsArray(query.organisationId),
    page: getFirst(query.page),
    publicationIds: getAsArray(query.publicationId),
    releaseTypes: validReleaseTypes.length > 0 ? validReleaseTypes : undefined,
    releaseVersionId: getFirst(query.releaseVersionId),
    search: getFirst(query.search),
    sortBy:
      query.sortBy && isOneOf(query.sortBy, searchDataSortOptions)
        ? query.sortBy
        : 'newest',
    themeIds: getAsArray(query.themeId),
  };
}
