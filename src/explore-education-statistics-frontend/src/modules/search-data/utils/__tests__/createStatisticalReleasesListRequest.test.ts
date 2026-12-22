import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import createStatisticalReleasesListRequest, {
  createStatisticalReleasesSuggestRequest,
  getParamsFromQuery,
} from '../createStatisticalReleasesListRequest';

describe('createStatisticalReleasesListRequest', () => {
  test('returns minimal request with default values when no filters', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = createStatisticalReleasesListRequest(testQuery);

    expect(result).toEqual({
      page: 1,
      search: '',
      sortBy: 'newest',
    });
  });

  test('returns raw filter params without an OData filter', () => {
    const testQuery: SearchDataPageQuery = {
      organisationId: 'organisation-1',
      releaseType: 'AccreditedOfficialStatistics',
      themeId: ['theme-1', 'theme-2'],
      sortBy: 'title',
      page: 2,
      search: 'test search',
    };

    const result = createStatisticalReleasesListRequest(testQuery);

    expect(result).toEqual({
      organisationIds: ['organisation-1'],
      page: 2,
      releaseTypes: ['AccreditedOfficialStatistics'],
      search: 'test search',
      sortBy: 'title',
      themeIds: ['theme-1', 'theme-2'],
    });
    expect(result).not.toHaveProperty('filter');
    expect(result).not.toHaveProperty('orderBy');
  });

  test('excludes invalid release types', () => {
    const testQuery: SearchDataPageQuery = {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      releaseType: 'InvalidType' as any,
    };

    const result = createStatisticalReleasesListRequest(testQuery);

    expect(result.releaseTypes).toBeUndefined();
  });

  test.each(['a', 'ab', 'test search term'])(
    'includes search term %p regardless of length',
    search => {
      const result = createStatisticalReleasesListRequest({ search });

      expect(result.search).toBe(search);
    },
  );
});

describe('createStatisticalReleasesSuggestRequest', () => {
  test('returns request with search term and organisation filter', () => {
    const testQuery: SearchDataPageQuery = {
      organisationId: 'organisation-1',
    };

    const result = createStatisticalReleasesSuggestRequest(
      testQuery,
      'test search',
    );

    expect(result).toEqual({
      organisationIds: ['organisation-1'],
      page: 1,
      search: 'test search',
      sortBy: 'newest',
    });
  });
});

describe('getParamsFromQuery', () => {
  test.each([
    { search: ' pupils ', expected: 'pupils' },
    { search: '   ', expected: '' },
  ])('trims search term "$search"', ({ search, expected }) => {
    expect(getParamsFromQuery({ search }).search).toBe(expected);
    expect(createStatisticalReleasesListRequest({ search }).search).toBe(
      expected,
    );
  });

  test('returns undefined organisationIds when query is empty', () => {
    const result = getParamsFromQuery({});

    expect(result.organisationIds).toBeUndefined();
  });

  test('converts single organisationId to array', () => {
    const result = getParamsFromQuery({ organisationId: 'organisation-1' });

    expect(result.organisationIds).toEqual(['organisation-1']);
  });

  test('keeps organisationId array as is', () => {
    const result = getParamsFromQuery({
      organisationId: ['organisation-1', 'organisation-2'],
    });

    expect(result.organisationIds).toEqual([
      'organisation-1',
      'organisation-2',
    ]);
  });

  test.each([undefined, '', '   '])(
    'returns newest when sorting by relevance with search term %p',
    search => {
      const query: SearchDataPageQuery = { search, sortBy: 'relevance' };

      expect(getParamsFromQuery(query).sortBy).toBe('newest');
      expect(createStatisticalReleasesListRequest(query).sortBy).toBe('newest');
    },
  );

  test.each(['a', 'pupils'])(
    'returns relevance when sorting by relevance with search term %p',
    search => {
      const query: SearchDataPageQuery = { search, sortBy: 'relevance' };

      expect(getParamsFromQuery(query).sortBy).toBe('relevance');
      expect(createStatisticalReleasesListRequest(query).sortBy).toBe(
        'relevance',
      );
    },
  );
});
