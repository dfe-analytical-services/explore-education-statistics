import { odata } from '@azure/search-documents';
import {
  releaseTypes as statisticsReleaseTypes,
  ReleaseType,
} from '@common/services/types/releaseType';
import getAsArray from '@common/utils/getAsArray';
import getFirst from '@common/utils/getFirst';
import locationLevelsMap, {
  GeographicLevelCode,
} from '@common/utils/locationLevelsMap';
import parseNumber from '@common/utils/number/parseNumber';
import isOneOf from '@common/utils/type-guards/isOneOf';
import {
  PublicationSortOption,
  publicationSortOptions,
} from '@frontend/modules/find-statistics/utils/publicationSortOptions';
import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import { AzureDataSetListRequest } from '@frontend/services/azureDataSetService';
import { AzureOrderByParam } from '@frontend/services/azurePublicationService';
import { DataSetType } from '@frontend/services/dataSetFileService';
import omitBy from 'lodash/omitBy';

export function createDataSetSuggestRequest(
  query: SearchDataPageQuery,
  searchTerm: string,
): AzureDataSetListRequest {
  const {
    dataSetType,
    geographicLevels,
    latestDataOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    sortBy,
    themeIds,
  } = getParamsFromQuery(query);

  const orderBy = getSortParam(sortBy);

  const filter = buildODataFilter({
    dataSetType,
    geographicLevels,
    latestDataOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    themeIds,
  });

  return omitBy(
    {
      filter,
      page: parseNumber(query.page) ?? 1,
      search: searchTerm,
      orderBy,
    },
    value => typeof value === 'undefined',
  );
}

export default function createDataSetListRequest(
  query: SearchDataPageQuery,
): AzureDataSetListRequest {
  const {
    dataSetType,
    geographicLevels,
    latestDataOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    search: searchParam,
    sortBy,
    themeIds,
  } = getParamsFromQuery(query);

  const orderBy = getSortParam(sortBy);

  const filter = buildODataFilter({
    dataSetType,
    geographicLevels,
    latestDataOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    themeIds,
  });

  const minSearchCharacters = 3;
  const search =
    searchParam && searchParam.length >= minSearchCharacters ? searchParam : '';

  return omitBy(
    {
      filter,
      page: parseNumber(query.page) ?? 1,
      search,
      orderBy,
    },
    value => typeof value === 'undefined',
  );
}

interface SearchFilters {
  geographicLevels?: string[];
  dataSetType: string;
  latestDataOnly?: boolean;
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

  if (filters.latestDataOnly && !isFilteredByRelease) {
    conditions.push(odata`latestData eq true`);
  }

  if (filters.dataSetType === 'api') {
    // conditions.push(odata`api eq ${filters.hasApiDataSet}`);
    // "ne" stands for "not equal".
    conditions.push(`api/id ne null and api/id ne ''`);
  }

  // Combine everything or return undefined if no filters were provided
  return conditions.length > 0 ? conditions.join(' and ') : undefined;
}

function getSortParam(sortBy: PublicationSortOption): AzureOrderByParam {
  switch (sortBy) {
    case 'relevance':
      return undefined;
    case 'title':
      return 'title asc, published desc';
    case 'oldest':
      return 'published asc, title asc';
    default:
      return 'published desc, title asc';
  }
}

export function getParamsFromQuery(query: SearchDataPageQuery) {
  const releaseTypesArray = getAsArray(query.releaseType) ?? [];

  const validReleaseTypes = releaseTypesArray.filter(type =>
    isOneOf(type, Object.keys(statisticsReleaseTypes)),
  ) as ReleaseType[];

  const geographicLevelsArray = getAsArray(query.geographicLevel) ?? [];

  const validGeographicLevels = geographicLevelsArray.filter(type =>
    isOneOf(
      type,
      Object.values(locationLevelsMap).map(level => level.code),
    ),
  ) as GeographicLevelCode[];

  return {
    dataSetType: query.dataSetType === 'api' ? 'api' : ('all' as DataSetType),
    geographicLevels:
      validGeographicLevels.length > 0 ? validGeographicLevels : undefined,
    latestDataOnly: !query.latestDataOnly || query.latestDataOnly !== 'false',
    organisationIds: getAsArray(query.organisationId),
    page: getFirst(query.page),
    publicationIds: getAsArray(query.publicationId),
    releaseTypes: validReleaseTypes.length > 0 ? validReleaseTypes : undefined,
    releaseVersionId: getFirst(query.releaseVersionId),
    search: getFirst(query.search),
    sortBy:
      query.sortBy && isOneOf(query.sortBy, publicationSortOptions)
        ? query.sortBy
        : 'newest',
    themeIds: getAsArray(query.themeId),
  };
}
