import render from '@common-test/render';
import {
  testPublicationSummary,
  testReleaseVersionSummary,
} from '@frontend/modules/find-statistics/__tests__/__data__/testReleaseData';
import {
  testFinalResult,
  testTableDataResponse,
} from '@frontend/modules/table-tool/components/__tests__/__data__/tableData';
import TableToolSearchPage from '@frontend/modules/table-tool/TableToolSearchPage';
import tableToolSearchCache, {
  cacheKey,
} from '@frontend/modules/table-tool/utils/tableToolSearchCache';
import { logEvent } from '@frontend/services/googleAnalyticsService';
import _tableBuilderService from '@common/services/tableBuilderService';
import tableToolSearchService, {
  FatalError,
  PipelineStage,
  SearchStreamOptions,
  StageComplete,
  TtSearchStreamMessage,
} from '@frontend/services/tableToolSearchService';
import { act, screen, waitFor, within } from '@testing-library/react';
import mockRouter from 'next-router-mock';

jest.mock('@frontend/services/tableToolSearchService', () => {
  const actual = jest.requireActual(
    '@frontend/services/tableToolSearchService',
  );
  return {
    __esModule: true,
    ...actual,
    default: {
      postSearchStream: jest.fn(),
    },
  };
});

jest.mock('@common/services/tableBuilderService');
jest.mock('@frontend/services/googleAnalyticsService');

const mockPostSearchStream =
  tableToolSearchService.postSearchStream as jest.Mock;
const tableBuilderService = jest.mocked(_tableBuilderService);

describe('TableToolSearchPage', () => {
  beforeEach(() => {
    mockPostSearchStream.mockClear();
    tableBuilderService.getTableData.mockResolvedValue(testTableDataResponse);
  });

  test('renders the page correctly with search form', () => {
    render(
      <TableToolSearchPage
        publicationSummary={testPublicationSummary}
        latestReleaseVersion={testReleaseVersionSummary}
      />,
    );

    expect(
      screen.getByRole('heading', {
        name: 'Pupil attendance in schools',
        level: 1,
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByLabelText('Search these statistics'),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('button', {
        name: /Help and example searches/,
      }),
    ).toBeInTheDocument();

    expect(screen.queryByText('Processing request')).not.toBeInTheDocument();
  });

  test('successfully progresses through all pipeline stages and renders final results', async () => {
    const { user } = render(
      <TableToolSearchPage
        publicationSummary={testPublicationSummary}
        latestReleaseVersion={testReleaseVersionSummary}
      />,
    );

    // Capture the callbacks so we can stream fake data to the component
    let capturedOptions: SearchStreamOptions;
    mockPostSearchStream.mockImplementation((_params, options) => {
      capturedOptions = options;
      return Promise.resolve();
    });

    const input = screen.getByLabelText('Search these statistics');
    const submitBtn = screen.getByRole('button', { name: 'Search' });

    await user.type(input, 'test search term');
    await user.click(submitBtn);

    expect(mockPostSearchStream).toHaveBeenCalledWith(
      {
        userQuery: 'test search term',
        publicationId: 'publication-summary-1',
      },
      expect.anything(),
    );

    act(() => {
      capturedOptions.onMessage({ stage: PipelineStage.STARTING });
    });

    expect(
      screen.getByText('Analysing "test search term"'),
    ).toBeInTheDocument();
    expect(screen.getByText('Processing request')).toBeInTheDocument();

    act(() => {
      capturedOptions.onMessage({
        stage: PipelineStage.RETRIEVED,
        data: {
          datasets: [
            {
              title: 'Dataset A',
              relevanceScore: 10,
              rawRelevanceScore: 0.1,
              publicationId: 'test-publication-id',
              publicationSlug: 'test-publication-slug',
              publicationTitle: 'Test publication title',
              releaseSlug: 'test-release-slug',
              releaseVersionId: 'test-release-version-id',
              dataSetFileId: '',
              description: '',
              fileId: 'file-id-a',
              subjectId: '',
              filters: [],
              indicators: [],
            },
            {
              title: 'Dataset B',
              relevanceScore: 85.5,
              rawRelevanceScore: 0.5,
              publicationId: 'test-publication-id',
              publicationSlug: 'test-publication-slug',
              publicationTitle: 'Test publication title',
              releaseSlug: 'test-release-slug',
              releaseVersionId: 'test-release-version-id',
              dataSetFileId: '',
              description: '',
              fileId: 'file-id-b',
              subjectId: '',
              filters: [],
              indicators: [],
            },
          ],
        },
      });
    });

    expect(
      screen.getByText('Identify relevant information from data sets'),
    ).toBeInTheDocument();
    expect(screen.getByText('Dataset A')).toBeInTheDocument();
    expect(screen.getByText('Dataset B')).toBeInTheDocument();

    act(() => {
      capturedOptions.onMessage({
        stage: PipelineStage.RERANKER,
        data: {
          datasets: [
            {
              fileId: 'file-1',
              title: 'Dataset B',
              relevanceScore: 85.5,
              relevanceReason: 'Test relevance reason',
              relevantFilters: [],
              dataSetFileId: 'dataset-file-id',
              description: 'description',
              publicationId: 'publication-id',
              publicationSlug: 'publication-slug',
              publicationTitle: 'publication-title',
              releaseSlug: 'release-slug',
              releaseVersionId: 'release-version-id',
              subjectId: 'subject-id',
            },
          ],
          queryRequirements: { filters: [], geography: [], timePeriod: '' },
          confidence: 'high',
          tokenUsage: {
            input: 100,
            output: 100,
          },
          cost: 0.4,
        },
      });
    });

    expect(
      screen.getByText('Choosing the most relevant data sets'),
    ).toBeInTheDocument();
    expect(screen.queryByText('Dataset A')).not.toBeInTheDocument();
    expect(screen.getByText('Dataset B')).toBeInTheDocument();
    expect(screen.getByText('85.5% relevance')).toBeInTheDocument();

    act(() => {
      capturedOptions.onMessage({
        stage: PipelineStage.COMPLETE,
        data: {
          datasets: [testFinalResult],
          tokenUsage: {
            input: 100,
            output: 100,
          },
          cost: 0.4,
        },
      });
    });

    expect(
      screen.getByRole('heading', { name: 'Test dataset title' }),
    ).toBeInTheDocument();
    expect(
      screen.getByText('Test AI relevance summary explanation.'),
    ).toBeInTheDocument();

    expect(screen.queryByText('Processing request')).not.toBeInTheDocument();
  });

  test('displays no results message', async () => {
    const { user } = render(
      <TableToolSearchPage
        publicationSummary={testPublicationSummary}
        latestReleaseVersion={testReleaseVersionSummary}
      />,
    );

    let capturedOptions: SearchStreamOptions;
    mockPostSearchStream.mockImplementation((_params, options) => {
      capturedOptions = options;
      return Promise.resolve();
    });

    await user.type(
      screen.getByLabelText('Search these statistics'),
      'abcdefg',
    );
    await user.click(screen.getByRole('button', { name: 'Search' }));

    act(() => {
      capturedOptions.onMessage({
        stage: PipelineStage.RETRIEVED,
        data: { datasets: [] },
      });
    });

    const warningMessage = screen.getByRole('alert');
    expect(
      within(warningMessage).getByText(
        /We couldn't find any results for your search./,
      ),
    ).toBeInTheDocument();

    expect(screen.queryByText('Processing request')).not.toBeInTheDocument();
  });

  test('displays an error message when a fatal error is thrown', async () => {
    const { user } = render(
      <TableToolSearchPage
        publicationSummary={testPublicationSummary}
        latestReleaseVersion={testReleaseVersionSummary}
      />,
    );

    mockPostSearchStream.mockRejectedValueOnce(
      new FatalError('Simulated pipeline failure'),
    );

    await user.type(
      screen.getByLabelText('Search these statistics'),
      'bad search',
    );
    await user.click(screen.getByRole('button', { name: 'Search' }));

    expect(
      await screen.findByText(
        'Search failed: Simulated pipeline failure. Please try again later.',
      ),
    ).toBeInTheDocument();
  });

  test('aborts the previous stream if a new search is submitted', async () => {
    const { user } = render(
      <TableToolSearchPage
        publicationSummary={testPublicationSummary}
        latestReleaseVersion={testReleaseVersionSummary}
      />,
    );

    mockPostSearchStream.mockImplementation(() => new Promise(() => {}));

    const input = screen.getByLabelText('Search these statistics');
    const submitBtn = screen.getByRole('button', { name: 'Search' });

    await user.type(input, 'first');
    await user.click(submitBtn);

    // Get the first abort signal passed to the service
    // mockPostSearchStream.mock.calls = [
    //   [ paramsObject1, optionsObject1 ],
    // ]
    const firstSignal = mockPostSearchStream.mock.calls[0][1].signal;
    expect(firstSignal.aborted).toBe(false);

    await user.clear(input);
    await user.type(input, 'second');
    await user.click(submitBtn);

    expect(firstSignal.aborted).toBe(true);

    expect(mockPostSearchStream).toHaveBeenCalledTimes(2);
  });

  describe('retaining searches', () => {
    const baseUrl = '/data-tables/publication-slug/search?prototype=true';

    const identity = {
      publicationId: testPublicationSummary.id,
      releaseVersionId: testReleaseVersionSummary.id,
    };

    const completeMessage: StageComplete = {
      stage: PipelineStage.COMPLETE,
      data: {
        datasets: [testFinalResult],
        tokenUsage: { input: 100, output: 100 },
        cost: 0.4,
      },
    };

    const renderPage = () =>
      render(
        <TableToolSearchPage
          publicationSummary={testPublicationSummary}
          latestReleaseVersion={testReleaseVersionSummary}
        />,
      );

    const captureSearches = () => {
      const searches: SearchStreamOptions[] = [];

      mockPostSearchStream.mockImplementation((_params, options) => {
        searches.push(options);
        return new Promise(() => {});
      });

      return searches;
    };

    /**
     * Text of every region that screen readers announce
     * changes to, including the implicit live regions of
     * `alert` and `status` roles.
     */
    const getLiveRegionText = () =>
      Array.from(
        document.querySelectorAll(
          '[aria-live], [role="alert"], [role="status"]',
        ),
        element => element.textContent,
      );

    const getCachedSearchCount = (): number =>
      JSON.parse(window.sessionStorage.getItem(cacheKey) ?? 'null')?.length ??
      0;

    // Next keeps the browser's URL in step with the router, but
    // next-router-mock doesn't. The page reads the browser's URL
    // on popstate events, which jsdom fires for fragment changes.
    const updateBrowserUrl = (url: string) => {
      window.history.replaceState(null, '', url);
    };

    beforeEach(() => {
      window.sessionStorage.clear();
      mockRouter.events.on('routeChangeComplete', updateBrowserUrl);
      mockRouter.events.on('hashChangeComplete', updateBrowserUrl);
      mockRouter.setCurrentUrl(baseUrl);
    });

    afterEach(() => {
      jest.useRealTimers();
      mockRouter.events.off('routeChangeComplete', updateBrowserUrl);
      mockRouter.events.off('hashChangeComplete', updateBrowserUrl);
      window.history.replaceState(null, '', '/');
      jest.restoreAllMocks();
    });

    /**
     * Simulate the browser going Back or Forward to a history
     * entry for this page, which Next handles without remounting.
     */
    const goToHistoryEntry = (url: string) => {
      act(() => {
        // Shallow, so only the popstate handling is tested.
        mockRouter.replace(url, undefined, { shallow: true });
        window.dispatchEvent(new PopStateEvent('popstate'));
      });
    };

    const submitSearch = async (
      user: ReturnType<typeof renderPage>['user'],
      query: string,
    ) => {
      const input = screen.getByLabelText('Search these statistics');
      await user.clear(input);
      await user.type(input, query);
      await user.click(screen.getByRole('button', { name: 'Search' }));
    };

    test('caches a completed search and adds its ID to the URL, keeping existing parameters and fragments', async () => {
      const searches = captureSearches();
      window.location.hash = '#searchResults';

      const { user } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'test search term',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(
        await screen.findByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();

      const { searchId } = mockRouter.query;

      expect(searchId).toEqual(expect.any(String));
      expect(mockRouter.query.prototype).toBe('true');
      expect(mockRouter.hash).toBe('#searchResults');

      expect(tableToolSearchCache.get(searchId as string, identity)).toEqual({
        query: 'test search term',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });
    });

    test('restores the query and results after remounting, without searching again', async () => {
      const searches = captureSearches();

      const { user, unmount } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'test search term',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      await waitFor(() => {
        expect(mockRouter.query.searchId).toEqual(expect.any(String));
      });

      unmount();
      jest.mocked(logEvent).mockClear();

      renderPage();

      expect(
        await screen.findByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();
      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'test search term',
      );

      expect(mockPostSearchStream).toHaveBeenCalledTimes(1);
      expect(logEvent).not.toHaveBeenCalled();
    });

    test('does not restore a search when the URL has no search ID', async () => {
      tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });

      renderPage();

      // Give any restoration a chance to happen.
      await act(async () => {});

      expect(screen.getByLabelText('Search these statistics')).toHaveValue('');
      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();
      expect(mockPostSearchStream).not.toHaveBeenCalled();
    });

    test('restores the search identified by the URL', async () => {
      tableToolSearchCache.save(identity, {
        query: 'other query',
        outcome: { kind: 'noResults' },
      });
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });

      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);

      renderPage();

      expect(
        await screen.findByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();
      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'cached query',
      );
      expect(
        screen.queryByText(/We couldn't find any results/),
      ).not.toBeInTheDocument();
      expect(mockRouter.query.searchId).toBe(searchId);
      expect(mockPostSearchStream).not.toHaveBeenCalled();
    });

    test('restores a search with no results without announcing it', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'noResults' },
      });

      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);

      renderPage();

      expect(
        await screen.findByText(/We couldn't find any results/),
      ).toBeInTheDocument();
      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'cached query',
      );
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
      expect(mockPostSearchStream).not.toHaveBeenCalled();
    });

    test('does not announce restored results to screen readers', () => {
      jest.useFakeTimers();

      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });

      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);

      renderPage();

      // Past the delay before `ScreenReaderMessage` fills its live region.
      act(() => {
        jest.advanceTimersByTime(500);
      });

      expect(
        screen.getByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();
      expect(getLiveRegionText()).not.toContain('Results');
    });

    test('announces live results to screen readers', async () => {
      const searches = captureSearches();

      const { user } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'test search term',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      await waitFor(() => {
        expect(getLiveRegionText()).toContain('Results');
      });
    });

    test.each([
      ['a missing entry', () => 'missing-id'],
      [
        'an entry for a different release version',
        () =>
          tableToolSearchCache.save(
            { ...identity, releaseVersionId: 'other-release-version' },
            { query: 'cached query', outcome: { kind: 'noResults' } },
          ),
      ],
      [
        'an entry for a different publication',
        () =>
          tableToolSearchCache.save(
            { ...identity, publicationId: 'other-publication' },
            { query: 'cached query', outcome: { kind: 'noResults' } },
          ),
      ],
      [
        'unparseable stored data',
        () => {
          window.sessionStorage.setItem(cacheKey, '{nope');
          return 'broken';
        },
      ],
      [
        'an invalid entry',
        () => {
          window.sessionStorage.setItem(
            cacheKey,
            JSON.stringify([{ id: 'invalid', ...identity, query: '' }]),
          );
          return 'invalid';
        },
      ],
    ])(
      'removes the search ID and shows an empty form for %s',
      async (_, getSearchId) => {
        mockRouter.setCurrentUrl(`${baseUrl}&searchId=${getSearchId()}`);

        renderPage();

        await waitFor(() => {
          expect(mockRouter.query.searchId).toBeUndefined();
        });

        expect(mockRouter.query.prototype).toBe('true');
        expect(screen.getByLabelText('Search these statistics')).toHaveValue(
          '',
        );
        expect(
          screen.queryByText(/We couldn't find any results/),
        ).not.toBeInTheDocument();
        expect(mockPostSearchStream).not.toHaveBeenCalled();
      },
    );

    test.each([
      [
        PipelineStage.RETRIEVED,
        {
          stage: PipelineStage.RETRIEVED,
          data: { datasets: [] },
        },
      ],
      [
        PipelineStage.RERANKER,
        {
          stage: PipelineStage.RERANKER,
          data: {
            datasets: [],
            queryRequirements: { filters: [], geography: [], timePeriod: null },
            confidence: 'low',
            tokenUsage: { input: 0, output: 0 },
            cost: 0,
          },
        },
      ],
      [
        PipelineStage.COMPLETE,
        {
          stage: PipelineStage.COMPLETE,
          data: {
            datasets: [],
            tokenUsage: { input: 0, output: 0 },
            cost: 0,
          },
        },
      ],
    ] as [string, TtSearchStreamMessage][])(
      'caches a search with no results from the "%s" stage',
      async (_, message) => {
        const searches = captureSearches();

        const { user } = renderPage();

        await user.type(
          screen.getByLabelText('Search these statistics'),
          'no results query',
        );
        await user.click(screen.getByRole('button', { name: 'Search' }));

        act(() => {
          searches[0].onMessage(message);
        });

        expect(screen.getByRole('alert')).toHaveTextContent(
          /We couldn't find any results/,
        );

        await waitFor(() => {
          expect(mockRouter.query.searchId).toEqual(expect.any(String));
        });

        expect(
          tableToolSearchCache.get(
            mockRouter.query.searchId as string,
            identity,
          ),
        ).toEqual({
          query: 'no results query',
          outcome: { kind: 'noResults' },
        });
      },
    );

    test('removes the previous search ID when a new search starts', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });

      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);
      captureSearches();

      const { user } = renderPage();

      const input = screen.getByLabelText('Search these statistics');
      await waitFor(() => expect(input).toHaveValue('cached query'));

      await user.clear(input);
      await user.type(input, 'new query');
      await user.click(screen.getByRole('button', { name: 'Search' }));

      expect(mockRouter.query.searchId).toBeUndefined();
      expect(mockRouter.query.prototype).toBe('true');
      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();

      // The previous search is still cached for its own URL.
      expect(tableToolSearchCache.get(searchId!, identity)).toBeDefined();
    });

    test('ignores messages from a search that has been aborted by a new search', async () => {
      const searches = captureSearches();

      const { user } = renderPage();

      const input = screen.getByLabelText('Search these statistics');
      const submit = screen.getByRole('button', { name: 'Search' });

      await user.type(input, 'first query');
      await user.click(submit);
      await user.clear(input);
      await user.type(input, 'second query');
      await user.click(submit);

      expect(searches[0].signal?.aborted).toBe(true);

      // The stream library doesn't call `onMessage` once aborted,
      // but the page shouldn't rely on that.
      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();
      expect(mockRouter.query.searchId).toBeUndefined();
      expect(getCachedSearchCount()).toBe(0);

      act(() => {
        searches[1].onMessage(completeMessage);
      });

      await waitFor(() => {
        expect(mockRouter.query.searchId).toEqual(expect.any(String));
      });

      expect(
        tableToolSearchCache.get(mockRouter.query.searchId as string, identity)
          ?.query,
      ).toBe('second query');
    });

    test('ignores messages that arrive after a search finishes early with no results', async () => {
      const searches = captureSearches();

      const { user } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'no results query',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      // Both messages in one network chunk: the stream library handles
      // the whole chunk, even after the first message aborts the stream.
      act(() => {
        searches[0].onMessage({
          stage: PipelineStage.RETRIEVED,
          data: { datasets: [] },
        });
        searches[0].onMessage(completeMessage);
      });

      expect(searches[0].signal?.aborted).toBe(true);
      expect(screen.getByRole('alert')).toHaveTextContent(
        /We couldn't find any results/,
      );
      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();

      await waitFor(() => {
        expect(mockRouter.query.searchId).toEqual(expect.any(String));
      });

      expect(getCachedSearchCount()).toBe(1);
      expect(
        tableToolSearchCache.get(mockRouter.query.searchId as string, identity),
      ).toEqual({
        query: 'no results query',
        outcome: { kind: 'noResults' },
      });
    });

    test('closes the stream when a search completes', async () => {
      const searches = captureSearches();

      const { user } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'test search term',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      expect(searches[0].signal?.aborted).toBe(false);

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(searches[0].signal?.aborted).toBe(true);
    });

    test('aborts an in-progress search when the page unmounts', async () => {
      const searches = captureSearches();

      const { user, unmount } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'test search term',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      unmount();

      expect(searches[0].signal?.aborted).toBe(true);
    });

    test('does not overwrite edits to the input when a search finishes', async () => {
      const searches = captureSearches();

      const { user } = renderPage();

      const input = screen.getByLabelText('Search these statistics');

      await user.type(input, 'test search term');
      await user.click(screen.getByRole('button', { name: 'Search' }));
      await user.clear(input);
      await user.type(input, 'edited query');

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      await waitFor(() => {
        expect(mockRouter.query.searchId).toEqual(expect.any(String));
      });

      expect(input).toHaveValue('edited query');
    });

    test('allows the same query to be retried after an error', async () => {
      mockPostSearchStream.mockRejectedValueOnce(
        new FatalError('Simulated pipeline failure'),
      );

      const { user } = renderPage();

      await user.type(
        screen.getByLabelText('Search these statistics'),
        'bad search',
      );
      await user.click(screen.getByRole('button', { name: 'Search' }));

      expect(
        await screen.findByText(
          'Search failed: Simulated pipeline failure. Please try again later.',
        ),
      ).toBeInTheDocument();

      captureSearches();

      await user.click(screen.getByRole('button', { name: 'Search' }));

      expect(mockPostSearchStream).toHaveBeenCalledTimes(2);
      expect(mockPostSearchStream).toHaveBeenLastCalledWith(
        { userQuery: 'bad search', publicationId: 'publication-summary-1' },
        expect.anything(),
      );
      expect(getCachedSearchCount()).toBe(0);
    });

    test('does not search again when the restored query is resubmitted', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });

      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);

      const { user } = renderPage();

      await waitFor(() =>
        expect(screen.getByLabelText('Search these statistics')).toHaveValue(
          'cached query',
        ),
      );

      await user.click(screen.getByRole('button', { name: 'Search' }));

      expect(mockPostSearchStream).not.toHaveBeenCalled();
    });

    test('shows the search from the URL after going back to an earlier history entry', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'earlier query',
        outcome: { kind: 'noResults' },
      });
      const earlierUrl = `${baseUrl}&searchId=${searchId}`;
      mockRouter.setCurrentUrl(earlierUrl);

      const searches = captureSearches();
      const { user } = renderPage();

      await waitFor(() =>
        expect(screen.getByLabelText('Search these statistics')).toHaveValue(
          'earlier query',
        ),
      );

      await submitSearch(user, 'later query');

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(
        await screen.findByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();

      goToHistoryEntry(earlierUrl);

      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'earlier query',
      );
      expect(
        screen.getByText(/We couldn't find any results for your search/),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();
    });

    test('aborts an in-progress search after going back to an earlier history entry', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'earlier query',
        outcome: { kind: 'noResults' },
      });
      const earlierUrl = `${baseUrl}&searchId=${searchId}`;
      mockRouter.setCurrentUrl(earlierUrl);

      const searches = captureSearches();
      const { user } = renderPage();

      await waitFor(() =>
        expect(screen.getByLabelText('Search these statistics')).toHaveValue(
          'earlier query',
        ),
      );

      await submitSearch(user, 'later query');

      goToHistoryEntry(earlierUrl);

      expect(searches[0].signal?.aborted).toBe(true);

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(mockRouter.query.searchId).toBe(searchId);
      expect(getCachedSearchCount()).toBe(1);
      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'earlier query',
      );
    });

    test('shows an empty form after going to a history entry with no search ID', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });
      mockRouter.setCurrentUrl(`${baseUrl}&searchId=${searchId}`);

      renderPage();

      expect(
        await screen.findByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();

      goToHistoryEntry(baseUrl);

      expect(screen.getByLabelText('Search these statistics')).toHaveValue('');
      expect(
        screen.queryByRole('heading', { name: 'Test dataset title' }),
      ).not.toBeInTheDocument();
    });

    test('keeps the current search after going to a history entry with the same search ID', async () => {
      const searchId = tableToolSearchCache.save(identity, {
        query: 'cached query',
        outcome: { kind: 'results', datasets: [testFinalResult] },
      });
      const url = `${baseUrl}&searchId=${searchId}`;
      mockRouter.setCurrentUrl(url);

      const { user } = renderPage();

      await waitFor(() =>
        expect(screen.getByLabelText('Search these statistics')).toHaveValue(
          'cached query',
        ),
      );

      await user.type(
        screen.getByLabelText('Search these statistics'),
        ' edited',
      );

      // e.g. going back after following an in-page link.
      goToHistoryEntry(`${url}#searchResults`);

      expect(screen.getByLabelText('Search these statistics')).toHaveValue(
        'cached query edited',
      );
      expect(
        screen.getByRole('heading', { name: 'Test dataset title' }),
      ).toBeInTheDocument();
    });

    test('aborts an in-progress search when navigating to another page', async () => {
      const searches = captureSearches();
      const { user } = renderPage();

      await submitSearch(user, 'test search term');

      act(() => {
        mockRouter.events.emit(
          'routeChangeStart',
          '/data-tables/publication-slug',
          {
            shallow: false,
          },
        );
      });

      expect(searches[0].signal?.aborted).toBe(true);

      act(() => {
        searches[0].onMessage(completeMessage);
      });

      expect(mockRouter.query.searchId).toBeUndefined();
      expect(getCachedSearchCount()).toBe(0);
    });

    test('does not abort an in-progress search for shallow route changes', async () => {
      const searches = captureSearches();
      const { user } = renderPage();

      await submitSearch(user, 'test search term');

      act(() => {
        mockRouter.events.emit('routeChangeStart', baseUrl, { shallow: true });
      });

      expect(searches[0].signal?.aborted).toBe(false);
    });
  });
});
