import testTenant from '@common-test/testTenant';
import { Tenant } from '@common/tenants';
import { createApiMocks } from '@frontend-test/apiRouteMocks';
import {
  initialiseAzureDataSetsSearchClient,
  initialiseAzurePublicationsSearchClient,
} from '@frontend/modules/api/search/initialiseAzureSearchClient';
import searchDatasets from '@frontend/pages/api/search-datasets';
import searchStatisticalReleases from '@frontend/pages/api/search-statistical-releases';
import suggestDatasets from '@frontend/pages/api/suggest-datasets';
import suggestPublications from '@frontend/pages/api/suggest-publications';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';
import { NextApiHandler } from 'next';

// Jest can't load the real package (it's ESM only), and the routes' filter
// builders only need `odata` from it at runtime.
jest.mock('@azure/search-documents', () => ({
  odata: (strings: TemplateStringsArray, ...values: unknown[]) =>
    strings.reduce(
      (acc, str, i) =>
        `${acc}${str}${i < values.length ? `'${values[i]}'` : ''}`,
      '',
    ),
}));
jest.mock('@common/services/logger');
jest.mock('@frontend/modules/api/search/initialiseAzureSearchClient', () => ({
  initialiseAzureDataSetsSearchClient: jest.fn(),
  initialiseAzurePublicationsSearchClient: jest.fn(),
}));
jest.mock('@frontend/utils/getCurrentTenant');

const eesCondition = "(tenant eq 'ees' or tenant eq null)";
const egsCondition = "tenant eq 'egs'";

const egsTenant: Tenant = { ...testTenant, key: 'egs' };

const themeId = 'b1a1e0d4-0000-4000-8000-000000000001';
const themeFilter = `search.in(themeId, '${themeId}', '|')`;

describe('search routes tenant filter', () => {
  const search = jest.fn();
  const suggest = jest.fn();

  beforeEach(() => {
    search.mockResolvedValue({ count: 0, results: [], facets: {} });
    suggest.mockResolvedValue({ results: [] });

    const client = { search, suggest } as never;
    jest
      .mocked(initialiseAzurePublicationsSearchClient)
      .mockReturnValue(client);
    jest.mocked(initialiseAzureDataSetsSearchClient).mockReturnValue(client);

    jest.mocked(getCurrentTenant).mockReturnValue(testTenant);
  });

  async function callRoute(
    handler: NextApiHandler,
    searchOptions: Record<string, unknown>,
  ) {
    const { req, res } = createApiMocks({
      method: 'POST',
      body: { searchOptions },
    });

    await handler(req, res);

    expect(res.statusCode).toBe(200);
  }

  // The routes build the filter from the request's fields. Data set searches
  // always filter on something (latest, non-superseded data), so there is no
  // case where they send only the tenant condition.
  describe.each([
    {
      route: 'search-datasets',
      handler: searchDatasets,
      client: search,
      defaultFilter: 'isSuperseded eq false and latestData eq true',
      themeFilter: `${themeFilter} and latestData eq true`,
    },
    {
      route: 'suggest-datasets',
      handler: suggestDatasets,
      client: suggest,
      defaultFilter: 'isSuperseded eq false and latestData eq true',
      themeFilter: `${themeFilter} and latestData eq true`,
    },
    {
      route: 'search-statistical-releases',
      handler: searchStatisticalReleases,
      client: search,
      defaultFilter: undefined,
      themeFilter,
    },
    {
      route: 'suggest-publications',
      handler: suggestPublications,
      client: suggest,
      defaultFilter: undefined,
      themeFilter,
    },
  ])('$route', ({ handler, client, defaultFilter, themeFilter: filter }) => {
    // Suggest routes only query once the search term is 3 or more characters.
    const searchTerm = 'pupils';

    function filterUsed() {
      expect(client).toHaveBeenCalledTimes(1);
      return client.mock.calls[0].at(-1).filter;
    }

    test('adds the EES tenant condition when no filters are chosen', async () => {
      await callRoute(handler, { search: searchTerm });

      expect(filterUsed()).toBe(
        defaultFilter ? `(${defaultFilter}) and ${eesCondition}` : eesCondition,
      );
    });

    test('adds the EES tenant condition to the filters chosen', async () => {
      await callRoute(handler, { search: searchTerm, themeIds: [themeId] });

      expect(filterUsed()).toBe(`(${filter}) and ${eesCondition}`);
    });

    test('adds the condition for another tenant to the filters chosen', async () => {
      jest.mocked(getCurrentTenant).mockReturnValue(egsTenant);

      await callRoute(handler, { search: searchTerm, themeIds: [themeId] });

      expect(filterUsed()).toBe(`(${filter}) and ${egsCondition}`);
    });

    test('ignores a raw filter sent by the browser', async () => {
      jest.mocked(getCurrentTenant).mockReturnValue(egsTenant);

      await callRoute(handler, {
        search: searchTerm,
        filter: "tenant eq 'ees'",
      });

      expect(filterUsed()).toBe(
        defaultFilter ? `(${defaultFilter}) and ${egsCondition}` : egsCondition,
      );
    });
  });
});
