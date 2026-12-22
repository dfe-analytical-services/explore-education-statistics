import {
  releaseTypes as statisticsReleaseTypes,
  ReleaseType,
} from '@common/services/types/releaseType';
import typedKeys from '@common/utils/object/typedKeys';
import isGuid from '@common/utils/string/isGuid';
import isOneOf from '@common/utils/type-guards/isOneOf';
import {
  SearchDataSortOption,
  searchDataSortOptions,
} from '@frontend/modules/search-data/utils/searchDataSortOptions';

/**
 * Helpers for turning the raw search params posted to the
 * search API routes into Azure search options.
 *
 * Request bodies come from the client, so every value is
 * validated here rather than trusting the request types.
 */

export type AzureOrderByParam =
  | 'published asc, title asc'
  | 'published desc, title asc'
  | 'title asc, published desc'
  | undefined;

export interface AzureSearchOptions {
  filter?: string;
  orderBy?: AzureOrderByParam;
  page: number;
  pageSize: number;
  search: string;
}

const defaultPageSize = 10;
const maxPageSize = 100;

// Azure rejects requests that skip more results than this.
const maxSkip = 100_000;

// Limits the size of the filter that can be built from a request. There are
// around 100 publications, so this is more than can be selected in the UI.
const maxIds = 200;

export function parseGuid(value: unknown): string | undefined {
  return typeof value === 'string' && isGuid(value) ? value : undefined;
}

export function parseGuidArray(value: unknown): string[] | undefined {
  const ids = parseStringArray(value)?.filter(isGuid).slice(0, maxIds);

  return ids?.length ? ids : undefined;
}

export function parseStringArray(value: unknown): string[] | undefined {
  if (!Array.isArray(value)) {
    return undefined;
  }

  const strings = value.filter(
    (item): item is string => typeof item === 'string' && item.length > 0,
  );

  return strings.length > 0 ? strings : undefined;
}

export function parseAllowedValues<T extends string>(
  value: unknown,
  allowedValues: readonly T[],
): T[] | undefined {
  const values = parseStringArray(value)?.filter(item =>
    isOneOf(item, allowedValues),
  );

  return values?.length ? values : undefined;
}

export function parseReleaseTypes(value: unknown): ReleaseType[] | undefined {
  return parseAllowedValues(value, typedKeys(statisticsReleaseTypes));
}

export function parsePageSize(value: unknown): number {
  return isPositiveInteger(value)
    ? Math.min(value, maxPageSize)
    : defaultPageSize;
}

export function parsePage(value: unknown, pageSize: number): number {
  const maxPage = Math.floor(maxSkip / pageSize) + 1;

  return isPositiveInteger(value) ? Math.min(value, maxPage) : 1;
}

export function parseSortBy(value: unknown): SearchDataSortOption {
  return isOneOf(value, searchDataSortOptions) ? value : 'newest';
}

export function getAzureOrderBy(
  sortBy: SearchDataSortOption,
): AzureOrderByParam {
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

function isPositiveInteger(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value > 0;
}
