import getLegacyDataCatalogueQuery from '@frontend/modules/search-data/utils/getLegacyDataCatalogueQuery';

describe('getLegacyDataCatalogueQuery', () => {
  test('leaves combined search queries unchanged', () => {
    expect(
      getLegacyDataCatalogueQuery({
        search: 'pupils',
        latestOnly: 'false',
        publicationId: 'publication-1',
        releaseVersionId: 'release-1',
        themeId: 'theme-2',
      }),
    ).toBeUndefined();
  });

  test('maps old catalogue filters and preserves the release filter', () => {
    expect(
      getLegacyDataCatalogueQuery({
        searchTerm: 'pupils',
        latestOnly: 'false',
        sortBy: 'title',
        themeId: 'theme-1',
        publicationId: 'publication-1',
        releaseVersionId: 'release-1',
        geographicLevel: 'NAT',
        page: '2',
      }),
    ).toEqual({
      search: 'pupils',
      latestOnly: 'false',
      sortBy: 'title',
      publicationId: 'publication-1',
      releaseVersionId: 'release-1',
      geographicLevel: 'NAT',
      page: '2',
    });
  });

  test('does not replace an explicit combined search term', () => {
    expect(
      getLegacyDataCatalogueQuery({
        searchTerm: 'old search',
        search: 'new search',
        themeId: 'theme-1',
      }),
    ).toEqual({
      search: 'new search',
      themeId: 'theme-1',
    });
  });

  test('removes searchTerm even when it is the only parameter', () => {
    expect(getLegacyDataCatalogueQuery({ searchTerm: 'pupils' })).toEqual({
      search: 'pupils',
      sortBy: 'relevance',
    });
  });

  test('sorts by relevance when the search term has no sort', () => {
    expect(
      getLegacyDataCatalogueQuery({
        searchTerm: 'pupils',
        latestOnly: 'false',
      }),
    ).toEqual({
      search: 'pupils',
      latestOnly: 'false',
      sortBy: 'relevance',
    });
  });
});
