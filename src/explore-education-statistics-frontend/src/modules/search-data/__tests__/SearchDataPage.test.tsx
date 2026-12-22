import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import { screen, waitFor, within } from '@testing-library/react';
import React from 'react';
import SearchDataPage, {
  getServerSideProps,
} from '@frontend/modules/search-data/SearchDataPage';
import _publicationService, {
  PublicationListSummary,
} from '@common/services/publicationService';
import _azureDataSetService from '@frontend/services/azureDataSetService';
import _azurePublicationService from '@frontend/services/azurePublicationService';
import _organisationService from '@frontend/services/organisationService';
import _themeService from '@common/services/themeService';
import { testThemeSummaries } from '@frontend/modules/find-statistics/__tests__/__data__/testThemeData';
import { testPublicationTree } from '@frontend/modules/search-data/__tests__/__data__/testPublicationTree';
import { PaginatedList } from '@common/services/types/pagination';
import { testPublications } from '@frontend/modules/find-statistics/__tests__/__data__/testPublications';
import { testDataSetFileSummaries } from '@frontend/modules/data-catalogue/__data__/testDataSets';
import { testOrganisations } from '@frontend/modules/search-data/__tests__/__data__/testOrganisations';
import { logEvent as _logEvent } from '@frontend/services/googleAnalyticsService';
import { mock } from 'jest-mock-extended';
import { GetServerSidePropsContext } from 'next';

jest.mock('@azure/search-documents', () => ({
  SearchClient: jest.fn(),
  AzureKeyCredential: jest.fn(),
  odata: jest.fn(),
}));

jest.mock('@common/services/publicationService');
jest.mock('@frontend/services/azureDataSetService');
jest.mock('@frontend/services/azurePublicationService');
jest.mock('@frontend/services/organisationService');
jest.mock('@common/services/themeService');
jest.mock('@frontend/services/googleAnalyticsService');

const logEvent = jest.mocked(_logEvent);
const publicationService = jest.mocked(_publicationService);
const azureDataSetService = jest.mocked(_azureDataSetService);
const azurePublicationService = jest.mocked(_azurePublicationService);
const organisationService = jest.mocked(_organisationService);
const themeService = jest.mocked(_themeService);

const mockIsMedia = false;
jest.mock('@common/hooks/useMedia', () => ({
  useMobileMedia: () => {
    return {
      isMedia: mockIsMedia,
    };
  },
}));

const mockRouter = {
  pathname: '/data-catalogue',
  query: {},
  push: jest.fn(),
  replace: jest.fn(),
};

jest.mock('next/router', () => ({
  useRouter: () => mockRouter,
}));

describe('SearchDataPage', () => {
  const testDataSetsResults = {
    results: testDataSetFileSummaries,
    paging: {
      page: 1,
      pageSize: 10,
      totalPages: 1,
      totalResults: 2,
    },
  };

  const testPublicationsResults = {
    results: testPublications,
    paging: {
      page: 1,
      pageSize: 10,
      totalPages: 1,
      totalResults: 2,
    },
  } as PaginatedList<PublicationListSummary>;

  beforeEach(() => {
    mockRouter.pathname = '/data-catalogue';
    mockRouter.query = {};

    azureDataSetService.listDataSets.mockResolvedValue(testDataSetsResults);
    azurePublicationService.listStatisticalReleases.mockResolvedValue(
      testPublicationsResults,
    );
    publicationService.getPublicationTree.mockResolvedValue(
      testPublicationTree,
    );
    organisationService.list.mockResolvedValue(testOrganisations);
    themeService.listThemes.mockResolvedValue(testThemeSummaries);
  });

  afterEach(() => {
    jest.clearAllMocks();
  });

  describe('data search page', () => {
    test('renders the page title using the subject from a different tenant', async () => {
      render(<SearchDataPage />, { tenant: testTenant });

      expect(
        await screen.findByRole('heading', {
          name: 'Explore our testing statistics',
        }),
      ).toBeInTheDocument();

      expect(
        await screen.findByRole('heading', { name: '2 results' }),
      ).toBeInTheDocument();
    });

    test('renders page with search form and results', async () => {
      render(<SearchDataPage />);

      expect(
        await screen.findByRole('heading', {
          name: 'Explore our education statistics',
        }),
      ).toBeInTheDocument();

      expect(screen.getByRole('combobox')).toBeInTheDocument();

      expect(
        await screen.findByRole('heading', { name: '2 results' }),
      ).toBeInTheDocument();

      expect(
        await screen.findByTestId('data-set-file-list'),
      ).toBeInTheDocument();
      expect(screen.getByText('Data set 1')).toBeInTheDocument();
      expect(screen.getByText('Data set 2')).toBeInTheDocument();

      expect(
        screen.queryByRole('button', { name: 'Reset filters' }),
      ).not.toBeInTheDocument();
    });

    test('renders navigation tabs correctly', async () => {
      render(<SearchDataPage />);

      const nav = await screen.findByRole('navigation', {
        name: 'Search mode',
      });

      const links = within(nav).getAllByRole('link');

      expect(links).toHaveLength(2);

      await waitFor(() => {
        expect(links[0]).toHaveTextContent('Statistical releases (2)');
      });
      await waitFor(() => {
        expect(links[1]).toHaveTextContent('Data sets (2)');
      });
      expect(links[1]).toHaveAttribute('aria-current', 'page');
      expect(links[0]).toHaveAttribute('href', '/find-statistics');
      expect(links[1]).toHaveAttribute('href', '/data-catalogue');
    });

    test('preserves filters but drops pagination when switching tabs', async () => {
      mockRouter.query = { search: 'pupils', themeId: 'theme-id-1', page: '2' };

      render(<SearchDataPage />);

      const nav = await screen.findByRole('navigation', {
        name: 'Search mode',
      });
      expect(
        within(nav).getByRole('link', { name: /Statistical releases/ }),
      ).toHaveAttribute(
        'href',
        '/find-statistics?search=pupils&themeId=theme-id-1',
      );
    });

    test('renders help and related information section', async () => {
      render(<SearchDataPage />);

      expect(
        await screen.findByRole('heading', {
          name: 'Help and related information',
        }),
      ).toBeInTheDocument();

      const helpColumn = screen.getByTestId('related-info-column');

      expect(
        within(helpColumn).getByRole('button', {
          name: /What are statistical releases\?/,
        }),
      ).toBeInTheDocument();

      expect(
        within(helpColumn).getByRole('button', {
          name: /What are data sets\?/,
        }),
      ).toBeInTheDocument();

      expect(
        within(helpColumn).getByRole('link', { name: 'Glossary' }),
      ).toBeInTheDocument();
    });

    test('renders filters section', async () => {
      render(<SearchDataPage />);

      expect(
        await screen.findByRole('heading', { name: 'Filter and sort' }),
      ).toBeInTheDocument();

      expect(
        await screen.findByRole('group', { name: 'Filter by Organisation' }),
      ).toBeInTheDocument();

      expect(
        screen.getByRole('group', { name: 'Filter by Geographic Level' }),
      ).toBeInTheDocument();

      expect(
        screen.getByRole('group', { name: 'Show latest or all releases' }),
      ).toBeInTheDocument();

      expect(
        screen.getByRole('group', { name: 'Type of data' }),
      ).toBeInTheDocument();

      expect(
        screen.getByRole('group', { name: 'Filter by Release type' }),
      ).toBeInTheDocument();

      expect(
        screen.getByRole('group', { name: 'Sort by' }),
      ).toBeInTheDocument();
    });

    test('renders skip link to results', async () => {
      render(<SearchDataPage />);

      const skipLink = await screen.findByRole('link', {
        name: 'Skip to search results',
      });

      expect(skipLink).toHaveAttribute('href', '#searchResults');
    });

    test('displays message when no results found', async () => {
      azureDataSetService.listDataSets.mockResolvedValue({
        results: [],
        paging: {
          page: 1,
          pageSize: 10,
          totalPages: 0,
          totalResults: 0,
        },
      });

      render(<SearchDataPage />);

      expect(
        await screen.findByText('No data currently published.'),
      ).toBeInTheDocument();
    });

    test('displays message when no results found and is filtered', async () => {
      azureDataSetService.listDataSets.mockResolvedValue({
        results: [],
        paging: {
          page: 1,
          pageSize: 10,
          totalPages: 0,
          totalResults: 0,
        },
      });

      mockRouter.pathname = '/data-catalogue';
      mockRouter.query = { search: 'test' };

      render(<SearchDataPage />);

      expect(
        await screen.findByText('There are no matching results.'),
      ).toBeInTheDocument();
    });
  });

  describe('copy link to current page', () => {
    afterEach(() => {
      window.history.replaceState({}, '', '/');
    });

    test('renders the bookmark text and copy link button', async () => {
      render(<SearchDataPage />);

      expect(
        await screen.findByText(/Bookmark this page or/),
      ).toBeInTheDocument();
      expect(
        screen.getByText(/to come back to these results/),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('button', {
          name: 'copy the link to the current page',
        }),
      ).toBeInTheDocument();
    });

    test('copies the current page URL to the clipboard and announces it', async () => {
      window.history.replaceState(
        {},
        '',
        '/data-catalogue?search=pupils&themeId=theme-1&page=2',
      );

      const { user } = render(<SearchDataPage />);

      await waitFor(() => {
        expect(screen.getAllByText('2 results')).toHaveLength(2);
      });

      await user.click(
        screen.getByRole('button', {
          name: 'copy the link to the current page',
        }),
      );

      expect(
        await screen.findByText('Link copied to the clipboard'),
      ).toBeInTheDocument();

      expect(await window.navigator.clipboard.readText()).toBe(
        'http://localhost/data-catalogue?search=pupils&themeId=theme-1&page=2',
      );
    });
  });

  describe('filtering', () => {
    test('renders default sorted by text and no filtered string', async () => {
      render(<SearchDataPage />);

      expect(await screen.findByText(/sorted by newest/i)).toBeInTheDocument();

      expect(screen.queryByText('filtered by:')).not.toBeInTheDocument();
    });

    test('renders correct text when search term present', async () => {
      mockRouter.query = { search: 'test', sortBy: 'relevance' };

      render(<SearchDataPage />);

      expect(
        await screen.findByText(/sorted by relevance/i),
      ).toBeInTheDocument();

      expect(screen.getByText(/filtered by:/)).toBeInTheDocument();
      expect(screen.getByText(/Remove filter:/i)).toBeInTheDocument();
      expect(screen.getByText(/Search:/i)).toBeInTheDocument();
    });

    test.each(['all', ' all '])(
      'searches for the word "all" when "%s" is submitted',
      async searchTerm => {
        azureDataSetService.suggestDatasets.mockResolvedValue([]);

        const { user } = render(<SearchDataPage />);

        await user.type(screen.getByRole('combobox'), searchTerm);
        await user.click(screen.getByRole('button', { name: 'Search' }));

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            { query: { search: 'all', sortBy: 'relevance' } },
            undefined,
            { shallow: true },
          );
        });
      },
    );

    test('sorts by newest instead of relevance when there is no search term', async () => {
      mockRouter.query = { search: '', sortBy: 'relevance' };

      render(<SearchDataPage />);

      expect(await screen.findByText(/sorted by newest/i)).toBeInTheDocument();

      expect(screen.getByLabelText('Newest')).toBeChecked();
      expect(screen.queryByLabelText('Relevance')).not.toBeInTheDocument();
    });

    test('renders correct text when other filters present', async () => {
      mockRouter.query = {
        geographicLevel: 'NAT',
        releaseType: 'AdHocStatistics',
        dataSetType: 'api',
      };

      render(<SearchDataPage />);

      expect(await screen.findByText(/filtered by:/)).toBeInTheDocument();
      expect(
        screen.getByText(/Ad hoc statistics, National, API data sets only/),
      ).toBeInTheDocument();
      const resetButtons = screen.getAllByTestId('filter-reset');
      expect(resetButtons).toHaveLength(3);
    });

    test('renders correct text and reset button when organisations are selected', async () => {
      mockRouter.query = {
        organisationId: ['organisation-id-1', 'organisation-id-2'],
      };

      render(<SearchDataPage />);

      expect(await screen.findByText(/filtered by:/)).toBeInTheDocument();
      expect(
        screen.getByText(/Department for Education, Ofsted/),
      ).toBeInTheDocument();

      const resetButtons = screen.getAllByTestId('filter-reset');
      expect(resetButtons).toHaveLength(2);
      expect(resetButtons[0]).toHaveTextContent(
        'Organisation:Department for Education',
      );
      expect(resetButtons[1]).toHaveTextContent('Organisation:Ofsted');
    });

    test('does not render filter text for data filters on release search page', async () => {
      mockRouter.pathname = '/find-statistics';
      mockRouter.query = {
        geographicLevel: 'NAT',
        releaseType: 'AdHocStatistics',
        dataSetType: 'api',
      };

      render(<SearchDataPage />);

      expect(await screen.findByText(/filtered by:/)).toBeInTheDocument();
      expect(
        screen.queryByText(/Ad hoc statistics, National, API data sets only/),
      ).not.toBeInTheDocument();
      const resetButtons = screen.getAllByTestId('filter-reset');
      expect(resetButtons).toHaveLength(1);
    });

    describe('by release', () => {
      test('renders a release reset button using the title from the results', async () => {
        mockRouter.query = { releaseVersionId: 'release-version-1' };

        render(<SearchDataPage />);

        expect(await screen.findByText('2 results')).toBeInTheDocument();
        expect(screen.getByText(/filtered by:/)).toBeInTheDocument();

        const resetButtons = screen.getAllByTestId('filter-reset');
        expect(resetButtons).toHaveLength(1);
        expect(resetButtons[0]).toHaveTextContent('Release:Release 1');
        expect(
          screen.getByRole('button', { name: 'Clear all filters' }),
        ).toBeInTheDocument();
      });

      test('renders placeholder text in the release reset button when there are no results', async () => {
        azureDataSetService.listDataSets.mockResolvedValue({
          results: [],
          paging: { page: 1, pageSize: 10, totalPages: 0, totalResults: 0 },
        });
        mockRouter.query = { releaseVersionId: 'release-version-1' };

        render(<SearchDataPage />);

        expect(await screen.findByText('0 results')).toBeInTheDocument();

        const resetButtons = screen.getAllByTestId('filter-reset');
        expect(resetButtons).toHaveLength(1);
        expect(resetButtons[0]).toHaveTextContent('Release:Selected release');
      });

      test('renders show all releases as selected and no all releases reset button when filtered by release version', async () => {
        mockRouter.query = {
          releaseVersionId: 'release-version-1',
        };

        render(<SearchDataPage />);

        expect(await screen.findByText('2 results')).toBeInTheDocument();

        expect(
          screen.getByRole('group', { name: 'Show latest or all releases' }),
        ).toBeInTheDocument();
        expect(screen.getByLabelText('Show all releases')).toBeChecked();
        expect(
          screen.getByLabelText('Show latest releases only'),
        ).not.toBeChecked();

        const resetButtons = screen.getAllByTestId('filter-reset');
        expect(resetButtons).toHaveLength(1);
        expect(resetButtons[0]).toHaveTextContent('Release:Release 1');
      });

      test('does not render the all releases reset button when filtered by release version and latestOnly is false', async () => {
        mockRouter.query = {
          releaseVersionId: 'release-version-1',
          latestOnly: 'false',
        };

        render(<SearchDataPage />);

        expect(await screen.findByText('2 results')).toBeInTheDocument();

        const resetButtons = screen.getAllByTestId('filter-reset');
        expect(resetButtons).toHaveLength(1);
        expect(resetButtons[0]).toHaveTextContent('Release:Release 1');
      });

      test('removes the release version param when show latest releases only is selected', async () => {
        mockRouter.query = {
          releaseVersionId: 'release-version-1',
        };

        const { user } = render(<SearchDataPage />);

        await user.click(
          await screen.findByLabelText('Show latest releases only'),
        );

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            { query: { latestOnly: 'true', sortBy: 'newest' } },
            undefined,
            { shallow: true },
          );
        });
      });

      test('removes the release version param when the release reset button is clicked', async () => {
        mockRouter.query = {
          dataSetType: 'api',
          releaseVersionId: 'release-version-1',
        };

        const { user } = render(<SearchDataPage />);

        await waitFor(() => {
          expect(screen.getAllByTestId('filter-reset')[0]).toHaveTextContent(
            'Release:Release 1',
          );
        });

        await user.click(screen.getAllByTestId('filter-reset')[0]);

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            {
              query: { dataSetType: 'api', sortBy: 'newest' },
            },
            undefined,
            { shallow: true },
          );
        });
      });

      test('removes the release version param when a theme is selected', async () => {
        mockRouter.query = {
          publicationId: 'publication-id-1',
          releaseVersionId: 'release-version-1',
        };

        const { user } = render(<SearchDataPage />);

        await user.click(
          await screen.findByRole('checkbox', { name: 'Theme 2' }),
        );

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            {
              query: {
                publicationId: ['publication-id-1'],
                themeId: ['theme-id-2'],
              },
            },
            undefined,
            { shallow: true },
          );
        });
      });

      test('removes the release version param when a publication filter is reset', async () => {
        mockRouter.query = {
          publicationId: 'publication-id-1',
          releaseVersionId: 'release-version-1',
        };

        const { user } = render(<SearchDataPage />);

        await user.click(
          await screen.findByRole('button', {
            name: /Publication:\s*Publication Title 1/,
          }),
        );

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            { query: { sortBy: 'newest' } },
            undefined,
            { shallow: true },
          );
        });
      });

      test('removes the release version param when clear all filters is clicked', async () => {
        mockRouter.query = { releaseVersionId: 'release-version-1' };

        const { user } = render(<SearchDataPage />);

        await user.click(
          await screen.findByRole('button', { name: 'Clear all filters' }),
        );

        await waitFor(() => {
          expect(mockRouter.push).toHaveBeenCalledWith(
            { query: { sortBy: 'newest' } },
            undefined,
            { shallow: true },
          );
        });
      });

      test('does not render the release reset button on the release search page', async () => {
        mockRouter.pathname = '/find-statistics';
        mockRouter.query = { releaseVersionId: 'release-version-1' };

        render(<SearchDataPage />);

        expect(
          await screen.findByText(/sorted by newest/i),
        ).toBeInTheDocument();
        expect(screen.queryByTestId('filter-reset')).not.toBeInTheDocument();
      });
    });
  });

  describe('analytics events', () => {
    test('logs filter events with the Data catalogue category on the data sets tab', async () => {
      const { user } = render(<SearchDataPage />);

      await user.click(
        await screen.findByRole('checkbox', {
          name: 'Department for Education',
        }),
      );

      await waitFor(() => {
        expect(logEvent).toHaveBeenCalledWith({
          category: 'Data catalogue',
          action: 'Data sets filtered by organisationId',
          label: 'organisation-id-1',
        });
      });
    });

    test('logs filter events with the Find statistics category on the releases tab', async () => {
      mockRouter.pathname = '/find-statistics';

      const { user } = render(<SearchDataPage />);

      await user.click(
        await screen.findByRole('checkbox', {
          name: 'Department for Education',
        }),
      );

      await waitFor(() => {
        expect(logEvent).toHaveBeenCalledWith({
          category: 'Find statistics and data',
          action: 'Publications filtered by organisationId',
          label: 'organisation-id-1',
        });
      });
    });

    test('logs a reset event with the value when a multi-value filter is removed', async () => {
      mockRouter.query = { organisationId: ['organisation-id-1'] };

      const { user } = render(<SearchDataPage />);

      await user.click(
        await screen.findByRole('checkbox', {
          name: 'Department for Education',
        }),
      );

      await waitFor(() => {
        expect(logEvent).toHaveBeenCalledWith({
          category: 'Data catalogue',
          action: 'Reset organisationId filter',
          label: 'organisation-id-1',
        });
      });
    });

    test('logs the selected publication when filtering by theme and release', async () => {
      mockRouter.query = { themeId: 'theme-id-1' };

      const { user } = render(<SearchDataPage />);

      await user.click(
        await screen.findByRole('button', {
          name: 'Show 2 statistical releases for Theme 1',
        }),
      );
      await user.click(
        screen.getByRole('checkbox', { name: 'Publication Title 1' }),
      );

      await waitFor(() => {
        expect(logEvent).toHaveBeenCalledWith({
          category: 'Data catalogue',
          action: 'Data sets filtered by publicationId',
          label: 'publication-id-1',
        });
      });

      // Selecting the publication also deselects its theme, but this
      // wasn't the user's action so isn't logged.
      expect(logEvent).toHaveBeenCalledTimes(1);
    });

    test('logs a reset event when a theme is deselected', async () => {
      mockRouter.query = { themeId: 'theme-id-1' };

      const { user } = render(<SearchDataPage />);

      await user.click(
        await screen.findByRole('checkbox', { name: 'Theme 1' }),
      );

      await waitFor(() => {
        expect(logEvent).toHaveBeenCalledWith({
          category: 'Data catalogue',
          action: 'Reset themeId filter',
          label: 'theme-id-1',
        });
      });
    });
  });

  describe('releases search page', () => {
    beforeEach(() => {
      mockRouter.pathname = '/find-statistics';
    });

    test('renders page with search form and results', async () => {
      render(<SearchDataPage />);

      expect(
        await screen.findByRole('heading', {
          name: 'Explore our education statistics',
        }),
      ).toBeInTheDocument();

      expect(screen.getByRole('combobox')).toBeInTheDocument();

      expect(await screen.findByTestId('publicationsList')).toBeInTheDocument();
      expect(screen.getByText('Publication 1')).toBeInTheDocument();
      expect(screen.getByText('Publication 2')).toBeInTheDocument();
    });
    test('renders navigation with releases tab active', async () => {
      render(<SearchDataPage />);

      const nav = await screen.findByRole('navigation', {
        name: 'Search mode',
      });

      const links = within(nav).getAllByRole('link');

      expect(links[0]).toHaveAttribute('aria-current', 'page');
      expect(links[1]).not.toHaveAttribute('aria-current');
      expect(links[0]).toHaveAttribute('href', '/find-statistics');
      expect(links[1]).toHaveAttribute('href', '/data-catalogue');
    });

    test('does not show data-specific filters', async () => {
      render(<SearchDataPage />);

      await screen.findByRole('heading', { name: 'Filter and sort' });

      expect(
        screen.queryByRole('group', { name: 'Filter by Geographic Level' }),
      ).not.toBeInTheDocument();

      expect(
        screen.queryByRole('group', { name: 'Show latest or all releases' }),
      ).not.toBeInTheDocument();

      expect(
        screen.queryByRole('group', { name: 'Type of data' }),
      ).not.toBeInTheDocument();
    });
  });

  describe('getServerSideProps', () => {
    test('redirects legacy catalogue queries before fetching search results', async () => {
      const result = await getServerSideProps({
        ...mock<GetServerSidePropsContext>(),
        resolvedUrl: '/data-catalogue?searchTerm=pupils&latestOnly=false',
        query: { searchTerm: 'pupils', latestOnly: 'false' },
      });

      expect(result).toEqual({
        redirect: {
          destination:
            '/data-catalogue?latestOnly=false&search=pupils&sortBy=relevance',
          permanent: true,
        },
      });
      expect(azureDataSetService.listDataSets).not.toHaveBeenCalled();
    });

    test('keeps the page renderable when Azure search is unavailable', async () => {
      azureDataSetService.listDataSets.mockRejectedValue(
        new Error('Search unavailable'),
      );
      azurePublicationService.listStatisticalReleases.mockRejectedValue(
        new Error('Search unavailable'),
      );

      const result = await getServerSideProps({
        ...mock<GetServerSidePropsContext>(),
        query: {},
        resolvedUrl: '/data-catalogue',
      });

      expect(result).toHaveProperty('props.dehydratedState');
      render(<SearchDataPage />);
      expect(
        screen.getByRole('heading', {
          name: 'Explore our education statistics',
          level: 1,
        }),
      ).toBeInTheDocument();
      expect(
        await screen.findByText(
          'Cannot load data sets, please try again later.',
        ),
      ).toBeInTheDocument();
    });
  });
});
