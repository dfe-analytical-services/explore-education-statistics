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
  const themeId1 = 'b1a1e0d4-0000-4000-8000-000000000001';
  const themeId2 = 'b1a1e0d4-0000-4000-8000-000000000002';
  const themeId3 = 'b1a1e0d4-0000-4000-8000-000000000003';
  const organisationId1 = 'c2b2f1e5-0000-4000-8000-000000000001';
  const organisationId2 = 'c2b2f1e5-0000-4000-8000-000000000002';
  const releaseVersionId1 = 'e4d4b3a7-0000-4000-8000-000000000001';
  const publicationId1 = 'd3c3a2f6-0000-4000-8000-000000000001';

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
        themeIds: [themeId1, themeId2, themeId3],
      });

      expect(result.filter).toBe(
        `search.in(themeId, '${themeId1}|${themeId2}|${themeId3}', '|') and latestData eq true`,
      );
    });

    test('includes organisation filter when single organisationId provided', () => {
      const result = createDataSetSearchOptions({
        organisationIds: [organisationId1],
      });

      expect(result.filter).toBe(
        `isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, '${organisationId1}', '|')) and latestData eq true`,
      );
    });

    test('includes organisation filter when multiple organisationIds provided', () => {
      const result = createDataSetSearchOptions({
        organisationIds: [organisationId1, organisationId2],
      });

      expect(result.filter).toBe(
        `isSuperseded eq false and publishingOrganisationIds/any(g: search.in(g, '${organisationId1}|${organisationId2}', '|')) and latestData eq true`,
      );
    });

    test('includes publication filter when publicationIds provided', () => {
      const result = createDataSetSearchOptions({
        publicationIds: [publicationId1],
      });

      expect(result.filter).toBe(
        `search.in(publicationId, '${publicationId1}', '|') and latestData eq true`,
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
        themeIds: [themeId1, themeId2],
        publicationIds: [publicationId1],
        releaseTypes: ['AccreditedOfficialStatistics', 'OfficialStatistics'],
        geographicLevels: ['NAT', 'REG'],
      });

      expect(result.filter).toBe(
        `(search.in(themeId, '${themeId1}|${themeId2}', '|') or search.in(publicationId, '${publicationId1}', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics|OfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT|REG', '|')) and latestData eq true`,
      );
    });
  });

  describe('release version filter', () => {
    test('excludes latest data and superseded filters when releaseVersionId provided', () => {
      const result = createDataSetSearchOptions({
        releaseVersionId: releaseVersionId1,
        latestOnly: true,
      });

      expect(result.filter).toBe(`releaseVersionId eq '${releaseVersionId1}'`);
    });

    test('combines release version filter with other filters', () => {
      const result = createDataSetSearchOptions({
        themeIds: [themeId1],
        publicationIds: [publicationId1],
        releaseVersionId: releaseVersionId1,
        geographicLevels: ['NAT'],
        dataSetType: 'api',
      });

      expect(result.filter).toBe(
        `releaseVersionId eq '${releaseVersionId1}' and (search.in(themeId, '${themeId1}', '|') or search.in(publicationId, '${publicationId1}', '|')) and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and api/id ne null and api/id ne ''`,
      );
    });
  });

  describe('full request with all parameters', () => {
    test('returns complete options', () => {
      const result = createDataSetSearchOptions({
        page: 2,
        search: 'test search',
        sortBy: 'title',
        organisationIds: [organisationId1],
        themeIds: [themeId1],
        publicationIds: [publicationId1],
        releaseTypes: ['AccreditedOfficialStatistics'],
        geographicLevels: ['NAT'],
        dataSetType: 'api',
        latestOnly: true,
      });

      expect(result).toEqual({
        filter: `(search.in(themeId, '${themeId1}', '|') or search.in(publicationId, '${publicationId1}', '|')) and publishingOrganisationIds/any(g: search.in(g, '${organisationId1}', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics', '|') and geographicLevelDetails/any(g: search.in(g/code, 'NAT', '|')) and latestData eq true and api/id ne null and api/id ne ''`,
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
        themeIds: themeId1,
        organisationIds: [1, { id: organisationId1 }],
        releaseVersionId: 123,
      } as unknown as AzureDataSetListRequest);

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test.each([
      "abc' or 1 eq 1 or 'x",
      `${themeId1}' or 1 eq 1 or 'x`,
      `${themeId1}|${themeId2}`,
      'not-a-guid',
    ])('ignores id that is not a guid: %s', id => {
      const result = createDataSetSearchOptions({
        themeIds: [id],
        organisationIds: [id],
        publicationIds: [id],
        releaseVersionId: id,
      });

      expect(result.filter).toBe(
        'isSuperseded eq false and latestData eq true',
      );
    });

    test('keeps valid ids when others are invalid', () => {
      const result = createDataSetSearchOptions({
        themeIds: ['not-a-guid', themeId1],
      });

      expect(result.filter).toContain(`search.in(themeId, '${themeId1}', '|')`);
    });

    test('limits the number of ids', () => {
      const result = createDataSetSearchOptions({
        themeIds: Array(201).fill(themeId1),
      });

      expect(result.filter?.match(new RegExp(themeId1, 'g'))).toHaveLength(200);
    });

    test('limits pageSize', () => {
      expect(createDataSetSearchOptions({ pageSize: 100 }).pageSize).toBe(100);
      expect(createDataSetSearchOptions({ pageSize: 101 }).pageSize).toBe(100);
    });

    test.each([
      { pageSize: 10, maxPage: 10_001 },
      { pageSize: 3, maxPage: 33_334 },
    ])(
      'limits page so that no more than 100,000 results are skipped with pageSize $pageSize',
      ({ pageSize, maxPage }) => {
        expect(
          createDataSetSearchOptions({ page: maxPage, pageSize }).page,
        ).toBe(maxPage);
        expect(
          createDataSetSearchOptions({ page: maxPage + 1, pageSize }).page,
        ).toBe(maxPage);
        expect((maxPage - 1) * pageSize).toBeLessThanOrEqual(100_000);
      },
    );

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

    test('returns no orderBy when sorting by relevance with a search term', () => {
      const result = createDataSetSearchOptions({
        search: 'pupils',
        sortBy: 'relevance',
      });

      expect(result.orderBy).toBeUndefined();
    });

    test.each([undefined, '', '   '])(
      'orders by newest when sorting by relevance with search term %p',
      search => {
        const result = createDataSetSearchOptions({
          search,
          sortBy: 'relevance',
        });

        expect(result.orderBy).toBe('published desc, title asc');
        expect(result.search).toBe('');
      },
    );
  });
});
