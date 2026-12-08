import omit from 'lodash/omit';
import { ParsedUrlQuery } from 'querystring';

export default function getLegacyDataCatalogueQuery(
  query: ParsedUrlQuery,
): ParsedUrlQuery | undefined {
  if (!('searchTerm' in query)) {
    return undefined;
  }

  const { searchTerm } = query;
  const nextQuery = omit(query, 'searchTerm');

  if (searchTerm !== undefined && nextQuery.search === undefined) {
    nextQuery.search = searchTerm;

    if (nextQuery.sortBy === undefined) {
      nextQuery.sortBy = 'relevance';
    }
  }

  // Old catalogue links used a parent theme alongside a single publication.
  // Keeping both would now match either and widen the results to the theme.
  if (nextQuery.publicationId) {
    delete nextQuery.themeId;
  }

  return nextQuery;
}
