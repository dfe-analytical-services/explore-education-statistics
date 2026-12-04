export const searchDataSortOptions = [
  'newest',
  'oldest',
  'relevance',
  'title',
] as const;

export type SearchDataSortOption = (typeof searchDataSortOptions)[number];
