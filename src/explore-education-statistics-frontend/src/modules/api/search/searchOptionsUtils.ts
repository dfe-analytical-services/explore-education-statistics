import {
  releaseTypes as statisticsReleaseTypes,
  ReleaseType,
} from '@common/services/types/releaseType';
import typedKeys from '@common/utils/object/typedKeys';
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

export function parseString(value: unknown): string | undefined {
  return typeof value === 'string' && value.length > 0 ? value : undefined;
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

export function parsePage(value: unknown): number {
  return isPositiveInteger(value) ? value : 1;
}

export function parsePageSize(value: unknown): number {
  return isPositiveInteger(value) ? value : defaultPageSize;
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
