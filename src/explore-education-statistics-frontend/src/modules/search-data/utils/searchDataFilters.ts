export const searchDataFilters = [
  'dataSetType',
  'geographicLevel',
  'latestOnly',
  'organisationId',
  'publicationId',
  'releaseType',
  'releaseVersionId',
  'search',
  'themeId',
] as const;

export type SearchDataFilter = (typeof searchDataFilters)[number];
