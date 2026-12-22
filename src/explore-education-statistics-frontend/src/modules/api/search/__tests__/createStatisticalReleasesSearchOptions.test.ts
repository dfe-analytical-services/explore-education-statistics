import createStatisticalReleasesSearchOptions from '@frontend/modules/api/search/createStatisticalReleasesSearchOptions';
import { AzurePublicationListRequest } from '@frontend/services/azurePublicationService';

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

describe('createStatisticalReleasesSearchOptions', () => {
  const themeId1 = 'b1a1e0d4-0000-4000-8000-000000000001';
  const themeId2 = 'b1a1e0d4-0000-4000-8000-000000000002';
  const organisationId1 = 'c2b2f1e5-0000-4000-8000-000000000001';
  const organisationId2 = 'c2b2f1e5-0000-4000-8000-000000000002';

  test('returns default options when no filters', () => {
    const result = createStatisticalReleasesSearchOptions({});

    expect(result).toEqual({
      filter: undefined,
      orderBy: 'published desc, title asc',
      page: 1,
      pageSize: 10,
      search: '',
    });
  });

  test('includes organisation filter when single organisationId provided', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: [organisationId1],
    });

    expect(result.filter).toBe(
      `publishingOrganisationIds/any(g: search.in(g, '${organisationId1}', '|'))`,
    );
  });

  test('includes organisation filter when multiple organisationIds provided', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: [organisationId1, organisationId2],
    });

    expect(result.filter).toBe(
      `publishingOrganisationIds/any(g: search.in(g, '${organisationId1}|${organisationId2}', '|'))`,
    );
  });

  test('combines organisationId, releaseType and themeId filters', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: [organisationId1],
      releaseTypes: ['AccreditedOfficialStatistics'],
      themeIds: [themeId1, themeId2],
    });

    expect(result.filter).toBe(
      `publishingOrganisationIds/any(g: search.in(g, '${organisationId1}', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics', '|') and search.in(themeId, '${themeId1}|${themeId2}', '|')`,
    );
  });

  test('returns page, pageSize, search and orderBy from request', () => {
    const result = createStatisticalReleasesSearchOptions({
      page: 3,
      pageSize: 3,
      search: 'test search',
      sortBy: 'oldest',
    });

    expect(result).toEqual({
      filter: undefined,
      orderBy: 'published asc, title asc',
      page: 3,
      pageSize: 3,
      search: 'test search',
    });
  });

  test('returns no orderBy when sorting by relevance with a search term', () => {
    const result = createStatisticalReleasesSearchOptions({
      search: 'pupils',
      sortBy: 'relevance',
    });

    expect(result.orderBy).toBeUndefined();
  });

  test.each([undefined, '', '   '])(
    'orders by newest when sorting by relevance with search term %p',
    search => {
      const result = createStatisticalReleasesSearchOptions({
        search,
        sortBy: 'relevance',
      });

      expect(result.orderBy).toBe('published desc, title asc');
      expect(result.search).toBe('');
    },
  );

  test.each([
    "abc' or 1 eq 1 or 'x",
    `${themeId1}' or 1 eq 1 or 'x`,
    `${themeId1}|${themeId2}`,
    'not-a-guid',
  ])('ignores id that is not a guid: %s', id => {
    const result = createStatisticalReleasesSearchOptions({
      themeIds: [id],
      organisationIds: [id],
    });

    expect(result.filter).toBeUndefined();
  });

  test('keeps valid ids when others are invalid', () => {
    const result = createStatisticalReleasesSearchOptions({
      themeIds: ['not-a-guid', themeId1],
    });

    expect(result.filter).toContain(`search.in(themeId, '${themeId1}', '|')`);
  });

  test('limits the number of ids', () => {
    const result = createStatisticalReleasesSearchOptions({
      themeIds: Array(201).fill(themeId1),
    });

    expect(result.filter?.match(new RegExp(themeId1, 'g'))).toHaveLength(200);
  });

  test('limits pageSize', () => {
    expect(
      createStatisticalReleasesSearchOptions({ pageSize: 100 }).pageSize,
    ).toBe(100);
    expect(
      createStatisticalReleasesSearchOptions({ pageSize: 101 }).pageSize,
    ).toBe(100);
  });

  test.each([
    { pageSize: 10, maxPage: 10_001 },
    { pageSize: 3, maxPage: 33_334 },
  ])(
    'limits page so that no more than 100,000 results are skipped with pageSize $pageSize',
    ({ pageSize, maxPage }) => {
      expect(
        createStatisticalReleasesSearchOptions({ page: maxPage, pageSize })
          .page,
      ).toBe(maxPage);
      expect(
        createStatisticalReleasesSearchOptions({ page: maxPage + 1, pageSize })
          .page,
      ).toBe(maxPage);
      expect((maxPage - 1) * pageSize).toBeLessThanOrEqual(100_000);
    },
  );

  test('ignores invalid and non-string values', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: organisationId1,
      releaseTypes: ['InvalidType'],
      themeIds: [null, 2],
      sortBy: 'invalid',
      page: '2',
    } as unknown as AzurePublicationListRequest);

    expect(result).toEqual({
      filter: undefined,
      orderBy: 'published desc, title asc',
      page: 1,
      pageSize: 10,
      search: '',
    });
  });
});
