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
      organisationIds: ['organisation-1'],
    });

    expect(result.filter).toBe(
      "publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|'))",
    );
  });

  test('includes organisation filter when multiple organisationIds provided', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: ['organisation-1', 'organisation-2'],
    });

    expect(result.filter).toBe(
      "publishingOrganisationIds/any(g: search.in(g, 'organisation-1|organisation-2', '|'))",
    );
  });

  test('combines organisationId, releaseType and themeId filters', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: ['organisation-1'],
      releaseTypes: ['AccreditedOfficialStatistics'],
      themeIds: ['theme-1', 'theme-2'],
    });

    expect(result.filter).toBe(
      "publishingOrganisationIds/any(g: search.in(g, 'organisation-1', '|')) and search.in(releaseType, 'AccreditedOfficialStatistics', '|') and search.in(themeId, 'theme-1|theme-2', '|')",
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

  test('returns no orderBy when sorting by relevance', () => {
    const result = createStatisticalReleasesSearchOptions({
      sortBy: 'relevance',
    });

    expect(result.orderBy).toBeUndefined();
  });

  test('ignores invalid and non-string values', () => {
    const result = createStatisticalReleasesSearchOptions({
      organisationIds: 'organisation-1',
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
