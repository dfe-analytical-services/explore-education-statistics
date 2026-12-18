import createDataSetSearchOptions from '@frontend/modules/api/search/createDataSetSearchOptions';
import { AzureDataSetListRequest } from '@frontend/services/azureDataSetService';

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

describe('createDataSetSearchOptions', () => {
  describe('with no filters', () => {
    test('returns default options', () => {
      const result = createDataSetSearchOptions({});

      expect(result).toEqual({
        filter: 'isSuperseded eq false and latestData eq true',
        orderBy: 'published desc, title asc',
        page: 1,
        pageSize: 10,
        search: '',
      });
    });

    test('returns default options when request is undefined', () => {
      const result = createDataSetSearchOptions(undefined);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
      expect(result.page).toBe(1);
    });
  });

  describe('filter building', () => {
    test('includes theme filter when themeIds provided', () => {
      const result = createDataSetSearchOptions({
        themeIds: ['theme-1', 'theme-2', 'theme-3'],
      });

      expect(result.filter).toBe(
        "search.in(themeId, 'theme-1|theme-2|theme-3', '|') and latestData eq true",
      );
    });

    test('includes organisation filter when single organisationId provided', () => {
      const result = createDataSetSearchOptions({
        organisationIds: ['organisation-1'],
      });

      expect(result.filter).toBe(
        "isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|')) and latestData eq true",
      );
    });

    test('includes organisation filter when multiple organisationIds provided', () => {
      const result = createDataSetSearchOptions({
        organisationIds: ['organisation-1', 'organisation-2'],
      });

      expect(result.filter).toBe(
        "isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, 'organisation-1|organisation-2', '|')) and latestData eq true",
      );
    });

    test('includes publication filter when publicationIds provided', () => {
      const result = createDataSetSearchOptions({
        publicationIds: ['pub-1'],
      });

      expect(result.filter).toBe(
        "search.in(publicationId, 'pub-1', '|') and latestData eq true",
      );
    });

    test('includes filter when multiple releaseTypes provided', () => {
      const result = createDataSetSearchOptions({
        releaseTypes: ['AccreditedOfficialStatistics', 'OfficialStatistics'],
      });

      expect(result.filter).toBe(
        "isSuperseded eq false and search.in(releaseType, 'AccreditedOfficialStatistics|OfficialStatistics', '|') and latestData eq true",
      );
    });

    test('excludes latest data filter when latestOnly is false', () => {
      const result = createDataSetSearchOptions({ latestOnly: false });

      expect(result.filter).toBe('isSuperseded eq false');
    });

    test('includes api filter when dataSetType is api', () => {
      const result = createDataSetSearchOptions({ dataSetType: 'api' });

      expect(result.filter).toBe(
        "isSuperseded eq false and latestData eq true and api/id ne null and api/id ne ''",
      );
    });

    test('excludes api filter when dataSetType is all', () => {
      const result = createDataSetSearchOptions({ dataSetType: 'all' });

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('combines themeId, publicationId, releaseType and geographicLevel filters', () => {
      const result = createDataSetSearchOptions({
        themeIds: ['theme-1', 'theme-2'],
        publicationIds: ['pub-1'],
        releaseTypes: ['AccreditedOfficialStatistics', 'OfficialStatistics'],
        geographicLevels: ['NAT', 'REG'],
      });

      expect(result.filter).toBe(
        "(search.in(themeId, 'theme-1|theme-2', '|') or search.in(publicationId, 'pub-1', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics|OfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT|REG', '|')) and latestData eq true",
      );
    });
  });

  describe('release version filter', () => {
    test('excludes latest data and superseded filters when releaseVersionId provided', () => {
      const result = createDataSetSearchOptions({
        releaseVersionId: 'release-version-1',
        latestOnly: true,
      });

      expect(result.filter).toBe("releaseVersionId eq 'release-version-1'");
    });

    test('combines release version filter with other filters', () => {
      const result = createDataSetSearchOptions({
        themeIds: ['theme-1'],
        publicationIds: ['pub-1'],
        releaseVersionId: 'release-version-1',
        geographicLevels: ['NAT'],
        dataSetType: 'api',
      });

      expect(result.filter).toBe(
        "releaseVersionId eq 'release-version-1' and (search.in(themeId, 'theme-1', '|') or search.in(publicationId, 'pub-1', '|')) and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and api/id ne null and api/id ne ''",
      );
    });
  });

  describe('full request with all parameters', () => {
    test('returns complete options', () => {
      const result = createDataSetSearchOptions({
        page: 2,
        search: 'test search',
        sortBy: 'title',
        organisationIds: ['organisation-1'],
        themeIds: ['theme-1'],
        publicationIds: ['pub-3'],
        releaseTypes: ['AccreditedOfficialStatistics'],
        geographicLevels: ['NAT'],
        dataSetType: 'api',
        latestOnly: true,
      });

      expect(result).toEqual({
        filter:
          "(search.in(themeId, 'theme-1', '|') or search.in(publicationId, 'pub-3', '|')) and publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and latestData eq true and api/id ne null and api/id ne ''",
        orderBy: 'title asc, published desc',
        page: 2,
        pageSize: 10,
        search: 'test search',
      });
    });
  });

  describe('validation of untrusted request values', () => {
    test('ignores invalid release types and geographic levels', () => {
      const result = createDataSetSearchOptions({
        releaseTypes: ['InvalidType'],
        geographicLevels: ['INVALID'],
      } as unknown as AzureDataSetListRequest);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('ignores non-array and non-string id values', () => {
      const result = createDataSetSearchOptions({
        themeIds: 'theme-1',
        organisationIds: [1, { id: 'organisation-1' }],
        releaseVersionId: 123,
      } as unknown as AzureDataSetListRequest);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('defaults invalid sortBy, page, pageSize and search', () => {
      const result = createDataSetSearchOptions({
        sortBy: 'published desc',
        page: -1,
        pageSize: 1.5,
        search: ['abc'],
      } as unknown as AzureDataSetListRequest);

      expect(result).toEqual({
        filter: 'isSuperseded eq false and latestData eq true',
        orderBy: 'published desc, title asc',
        page: 1,
        pageSize: 10,
        search: '',
      });
    });

    test('returns no orderBy when sorting by relevance', () => {
      const result = createDataSetSearchOptions({ sortBy: 'relevance' });

      expect(result.orderBy).toBeUndefined();
    });
  });
});
