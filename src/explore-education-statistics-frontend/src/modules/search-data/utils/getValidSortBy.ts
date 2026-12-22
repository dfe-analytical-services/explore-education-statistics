import isOneOf from '@common/utils/type-guards/isOneOf';
import {
  SearchDataSortOption,
  searchDataSortOptions,
} from '@frontend/modules/search-data/utils/searchDataSortOptions';

/**
 * Results can only be ranked by relevance when there is a search
 * term to rank them against, so fall back to newest without one.
 */
export default function getValidSortBy(
  sortBy: unknown,
  search?: string,
): SearchDataSortOption {
  if (
    !isOneOf(sortBy, searchDataSortOptions) ||
    (sortBy === 'relevance' && !search)
  ) {
    return 'newest';
  }

  return sortBy;
}
