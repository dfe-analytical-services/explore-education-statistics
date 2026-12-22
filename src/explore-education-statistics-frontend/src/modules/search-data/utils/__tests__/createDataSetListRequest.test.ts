import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import createDataSetListRequest, {
  createDataSetSuggestRequest,
  getParamsFromQuery,
} from '../createDataSetListRequest';

describe('createDataSetListRequest', () => {
  describe('with no filters', () => {
    test('returns minimal request with default values', () => {
      const testQuery: SearchDataPageQuery = {};

      const result = createDataSetListRequest(testQuery);

      expect(result).toEqual({
        dataSetType: 'all',
        latestOnly: true,
        page: 1,
        search: '',
        sortBy: 'newest',
      });
    });
  });

  describe('search term', () => {
    test.each(['a', 'ab', 'test search term'])(
      'includes search term %p regardless of length',
      search => {
        const result = createDataSetListRequest({ search });

        expect(result.search).toBe(search);
      },
    );
  });

  describe('full request with all parameters', () => {
    test('returns raw filter params without an OData filter', () => {
      const testQuery: SearchDataPageQuery = {
        page: 2,
        search: 'test search',
        sortBy: 'title',
        organisationId: 'organisation-1',
        themeId: 'theme-1',
        publicationId: 'pub-3',
        releaseType: 'AccreditedOfficialStatistics',
        releaseVersionId: 'release-version-1',
        geographicLevel: 'NAT',
        dataSetType: 'api',
        latestOnly: 'false',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result).toEqual({
        dataSetType: 'api',
        geographicLevels: ['NAT'],
        latestOnly: false,
        organisationIds: ['organisation-1'],
        page: 2,
        publicationIds: ['pub-3'],
        releaseTypes: ['AccreditedOfficialStatistics'],
        releaseVersionId: 'release-version-1',
        search: 'test search',
        sortBy: 'title',
        themeIds: ['theme-1'],
      });
      expect(result).not.toHaveProperty('filter');
      expect(result).not.toHaveProperty('orderBy');
    });

    test('excludes invalid release types and geographic levels', () => {
      const testQuery: SearchDataPageQuery = {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        releaseType: 'InvalidType' as any,
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        geographicLevel: 'INVALID' as any,
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.releaseTypes).toBeUndefined();
      expect(result.geographicLevels).toBeUndefined();
    });
  });
});

describe('createDataSetSuggestRequest', () => {
  test('returns request with search term', () => {
    const testQuery: SearchDataPageQuery = {};
    const testSearchTerm = 'test search';

    const result = createDataSetSuggestRequest(testQuery, testSearchTerm);

    expect(result).toEqual({
      dataSetType: 'all',
      latestOnly: true,
      page: 1,
      search: 'test search',
      sortBy: 'newest',
    });
  });

  test('includes release version id', () => {
    const testQuery: SearchDataPageQuery = {
      releaseVersionId: 'release-version-1',
    };

    const result = createDataSetSuggestRequest(testQuery, 'test search');

    expect(result.releaseVersionId).toBe('release-version-1');
  });
});

describe('getParamsFromQuery', () => {
  test.each([
    { search: ' pupils ', expected: 'pupils' },
    { search: '   ', expected: '' },
  ])('trims search term "$search"', ({ search, expected }) => {
    expect(getParamsFromQuery({ search }).search).toBe(expected);
    expect(createDataSetListRequest({ search }).search).toBe(expected);
  });

  test('returns default values when query is empty', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = getParamsFromQuery(testQuery);

    expect(result).toEqual({
      dataSetType: 'all',
      geographicLevels: undefined,
      latestOnly: true,
      organisationIds: undefined,
      page: undefined,
      publicationIds: undefined,
      releaseTypes: undefined,
      releaseVersionId: undefined,
      search: undefined,
      sortBy: 'newest',
      themeIds: undefined,
    });
  });

  test('converts single organisationId to array', () => {
    const testQuery: SearchDataPageQuery = {
      organisationId: 'organisation-1',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.organisationIds).toEqual(['organisation-1']);
  });

  test('keeps organisationId array as is', () => {
    const testQuery: SearchDataPageQuery = {
      organisationId: ['organisation-1', 'organisation-2'],
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.organisationIds).toEqual([
      'organisation-1',
      'organisation-2',
    ]);
  });

  test('converts single themeId to array', () => {
    const testQuery: SearchDataPageQuery = {
      themeId: 'theme-1',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.themeIds).toEqual(['theme-1']);
  });

  test('keeps themeId array as is', () => {
    const testQuery: SearchDataPageQuery = {
      themeId: ['theme-1', 'theme-2'],
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.themeIds).toEqual(['theme-1', 'theme-2']);
  });

  test('returns latestOnly as true by default', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = getParamsFromQuery(testQuery);

    expect(result.latestOnly).toBe(true);
  });

  test('returns latestOnly as true when not false', () => {
    const testQuery: SearchDataPageQuery = {
      latestOnly: 'true',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.latestOnly).toBe(true);
  });

  test('returns latestOnly as false when explicitly false', () => {
    const testQuery: SearchDataPageQuery = {
      latestOnly: 'false',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.latestOnly).toBe(false);
  });

  test('returns dataSetType as api when specified', () => {
    const testQuery: SearchDataPageQuery = {
      dataSetType: 'api',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.dataSetType).toBe('api');
  });

  test('returns dataSetType as all by default', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = getParamsFromQuery(testQuery);

    expect(result.dataSetType).toBe('all');
  });

  test('returns newest as default sortBy when undefined', () => {
    const testQuery: SearchDataPageQuery = {
      sortBy: undefined,
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.sortBy).toBe('newest');
  });

  test.each([undefined, '', '   '])(
    'returns newest when sorting by relevance with search term %p',
    search => {
      const query: SearchDataPageQuery = { search, sortBy: 'relevance' };

      expect(getParamsFromQuery(query).sortBy).toBe('newest');
      expect(createDataSetListRequest(query).sortBy).toBe('newest');
    },
  );

  test.each(['a', 'pupils'])(
    'returns relevance when sorting by relevance with search term %p',
    search => {
      const query: SearchDataPageQuery = { search, sortBy: 'relevance' };

      expect(getParamsFromQuery(query).sortBy).toBe('relevance');
      expect(createDataSetListRequest(query).sortBy).toBe('relevance');
    },
  );
});
