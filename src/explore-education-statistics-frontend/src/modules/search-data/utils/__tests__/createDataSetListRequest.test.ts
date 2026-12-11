import { SearchDataPageQuery } from '@frontend/modules/search-data/SearchDataPage';
import createDataSetListRequest, {
  createDataSetSuggestRequest,
  getParamsFromQuery,
} from '../createDataSetListRequest';

jest.mock('@azure/search-documents', () => ({
  SearchClient: jest.fn(),
  AzureKeyCredential: jest.fn(),
  odata: (strings: TemplateStringsArray, ...values: unknown[]) => {
    let result = '';
    strings.forEach((str, i) => {
      result += str;
      if (i < values.length) {
        result += `'${values[i]}'`;
      }
    });
    return result;
  },
}));

describe('createDataSetListRequest', () => {
  describe('with no filters', () => {
    test('returns minimal request with default values', () => {
      const testQuery: SearchDataPageQuery = {};

      const result = createDataSetListRequest(testQuery);

      expect(result).toEqual({
        page: 1,
        search: '',
        orderBy: 'published desc, title asc',
        filter: 'isSuperseded eq false and latestData eq true',
      });
    });
  });

  describe('search term', () => {
    test('includes search when search term is 3 characters', () => {
      const testQuery: SearchDataPageQuery = {
        search: 'abc',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.search).toBe('abc');
    });

    test('includes search when search term is more than 3 characters', () => {
      const testQuery: SearchDataPageQuery = {
        search: 'test search term',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.search).toBe('test search term');
    });

    test('excludes search when search term is less than 3 characters', () => {
      const testQuery: SearchDataPageQuery = {
        search: 'ab',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.search).toBe('');
    });
  });

  describe('filter building', () => {
    test('includes theme filter when themeIds provided', () => {
      const testQuery: SearchDataPageQuery = {
        themeId: ['theme-1', 'theme-2', 'theme-3'],
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "search.in(themeId, 'theme-1|theme-2|theme-3', '|') and latestData eq true",
      );
    });

    test('includes organisation filter when single organisationId provided', () => {
      const testQuery: SearchDataPageQuery = {
        organisationId: 'organisation-1',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|')) and latestData eq true",
      );
    });

    test('includes organisation filter when multiple organisationIds provided', () => {
      const testQuery: SearchDataPageQuery = {
        organisationId: ['organisation-1', 'organisation-2'],
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, 'organisation-1|organisation-2', '|')) and latestData eq true",
      );
    });

    test('includes publication filter when single publicationId provided', () => {
      const testQuery: SearchDataPageQuery = {
        publicationId: 'pub-1',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "search.in(publicationId, 'pub-1', '|') and latestData eq true",
      );
    });

    test('includes filter when multiple releaseTypes provided', () => {
      const testQuery: SearchDataPageQuery = {
        releaseType: ['AccreditedOfficialStatistics', 'OfficialStatistics'],
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "isSuperseded eq false and search.in(releaseType, 'AccreditedOfficialStatistics|OfficialStatistics', '|') and latestData eq true",
      );
    });

    test('excludes realeaseType filter when invalid releaseType provided', () => {
      const testInvalidQuery: SearchDataPageQuery = {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        releaseType: 'InvalidType' as any,
      };

      const result = createDataSetListRequest(testInvalidQuery);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('when latestDataOnly is undefined', () => {
      const testQuery: SearchDataPageQuery = {
        latestDataOnly: undefined,
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('excludes latestdata filter when latestDataOnly is false', () => {
      const testQuery: SearchDataPageQuery = {
        latestDataOnly: 'false',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe('isSuperseded eq false');
    });

    test('includes api filter when dataSetType is api', () => {
      const testQuery: SearchDataPageQuery = {
        dataSetType: 'api',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "isSuperseded eq false and latestData eq true and api/id ne null and api/id ne ''",
      );
    });

    test('excludes api filter when dataSetType is all', () => {
      const testQuery: SearchDataPageQuery = {
        dataSetType: 'all',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('excludes api filter when dataSetType is undefined', () => {
      const testQuery: SearchDataPageQuery = {
        dataSetType: undefined,
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('combines themeId, publicationId, releaseType and geographicLevel filters', () => {
      const testQuery: SearchDataPageQuery = {
        themeId: ['theme-1', 'theme-2'],
        publicationId: 'pub-1',
        releaseType: ['AccreditedOfficialStatistics', 'OfficialStatistics'],
        geographicLevel: ['NAT', 'REG'],
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "(search.in(themeId, 'theme-1|theme-2', '|') or search.in(publicationId, 'pub-1', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics|OfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT|REG', '|')) and latestData eq true",
      );
    });
  });

  describe('release version filter', () => {
    test('includes release version filter and excludes latest data and superseded filters when releaseVersionId provided', () => {
      const testQuery: SearchDataPageQuery = {
        releaseVersionId: 'release-version-1',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe("releaseVersionId eq 'release-version-1'");
    });

    test('excludes latest data filter when latestDataOnly is true and releaseVersionId provided', () => {
      const testQuery: SearchDataPageQuery = {
        releaseVersionId: 'release-version-1',
        latestDataOnly: 'true',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe("releaseVersionId eq 'release-version-1'");
    });

    test('combines release version filter with other filters', () => {
      const testQuery: SearchDataPageQuery = {
        themeId: 'theme-1',
        publicationId: 'pub-1',
        releaseVersionId: 'release-version-1',
        geographicLevel: 'NAT',
        dataSetType: 'api',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result.filter).toBe(
        "releaseVersionId eq 'release-version-1' and (search.in(themeId, 'theme-1', '|') or search.in(publicationId, 'pub-1', '|')) and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and api/id ne null and api/id ne ''",
      );
    });
  });

  describe('full request with all parameters', () => {
    test('returns complete request with all fields', () => {
      const testQuery: SearchDataPageQuery = {
        page: 2,
        search: 'test search',
        sortBy: 'title',
        organisationId: 'organisation-1',
        themeId: 'theme-1',
        publicationId: 'pub-3',
        releaseType: 'AccreditedOfficialStatistics',
        geographicLevel: 'NAT',
        dataSetType: 'api',
        latestDataOnly: 'true',
      };

      const result = createDataSetListRequest(testQuery);

      expect(result).toEqual({
        page: 2,
        search: 'test search',
        orderBy: 'title asc, published desc',
        filter:
          "(search.in(themeId, 'theme-1', '|') or search.in(publicationId, 'pub-3', '|')) and publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and latestData eq true and api/id ne null and api/id ne ''",
      });
    });
  });
});

describe('createDataSetSuggestRequest', () => {
  test('returns request with search term', () => {
    const testQuery: SearchDataPageQuery = {};
    const testSearchTerm = 'test search';

    const result = createDataSetSuggestRequest(testQuery, testSearchTerm);

    expect(result).toEqual({
      page: 1,
      search: 'test search',
      orderBy: 'published desc, title asc',
      filter: 'isSuperseded eq false and latestData eq true',
    });
  });

  test('includes release version filter', () => {
    const testQuery: SearchDataPageQuery = {
      releaseVersionId: 'release-version-1',
    };

    const result = createDataSetSuggestRequest(testQuery, 'test search');

    expect(result.filter).toBe("releaseVersionId eq 'release-version-1'");
  });
});

describe('getParamsFromQuery', () => {
  test('returns default values when query is empty', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = getParamsFromQuery(testQuery);

    expect(result).toEqual({
      dataSetType: 'all',
      geographicLevels: undefined,
      latestDataOnly: true,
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

  test('returns latestDataOnly as true by default', () => {
    const testQuery: SearchDataPageQuery = {};

    const result = getParamsFromQuery(testQuery);

    expect(result.latestDataOnly).toBe(true);
  });

  test('returns latestDataOnly as true when not false', () => {
    const testQuery: SearchDataPageQuery = {
      latestDataOnly: 'true',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.latestDataOnly).toBe(true);
  });

  test('returns latestDataOnly as false when explicitly false', () => {
    const testQuery: SearchDataPageQuery = {
      latestDataOnly: 'false',
    };

    const result = getParamsFromQuery(testQuery);

    expect(result.latestDataOnly).toBe(false);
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
});
