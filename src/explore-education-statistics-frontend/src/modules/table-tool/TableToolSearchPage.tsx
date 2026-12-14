import getPublicEnv from '@frontend/utils/publicEnv';
import Details from '@common/components/Details';
import ErrorMessage from '@common/components/ErrorMessage';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import PageNav from '@common/components/PageNav';
import ScreenReaderMessage from '@common/components/ScreenReaderMessage';
import WarningMessage from '@common/components/WarningMessage';
import PublishingOrganisations from '@common/modules/find-statistics/components/PublishingOrganisations';
import logger from '@common/services/logger';
import publicationService, {
  PublicationSummary,
  ReleaseVersionSummary,
} from '@common/services/publicationService';
import { Dictionary } from '@common/types';
import Page from '@frontend/components/Page';
import SearchForm from '@frontend/components/SearchForm';
import TableToolSearchFinalResult from '@frontend/modules/table-tool/components/TableToolSearchFinalResult';
import TableToolSearchShortlistedResult from '@frontend/modules/table-tool/components/TableToolSearchShortlistedResult';
import tableToolSearchCache, {
  SearchOutcome,
} from '@frontend/modules/table-tool/utils/tableToolSearchCache';
import { logEvent } from '@frontend/services/googleAnalyticsService';
import tableToolSearchService, {
  FatalError,
  PipelineStage,
  PipelineStageLabels,
  PipelineStageType,
  StageReranker,
  StageRetrieved,
} from '@frontend/services/tableToolSearchService';
import { GetServerSideProps, NextPage } from 'next';
import { useRouter } from 'next/router';
import { useEffect, useRef, useState } from 'react';
import FullPageTitle from '@frontend/components/FullPageTitle';

const GOOGLE_ANALYTICS_EVENT_CATEGORY = 'Table Tool Search';

export interface TableToolSearchPageProps {
  latestReleaseVersion: ReleaseVersionSummary;
  publicationSummary: PublicationSummary;
}

/**
 * Progress of an in-progress search.
 * Finished searches are held as a {@link SearchOutcome} instead.
 */
export interface SearchPipelineData {
  currentStage: PipelineStageType | null;
  retrievedData: StageRetrieved['data'] | null;
  rerankerData: StageReranker['data'] | null;
}

const initialPipelineData: SearchPipelineData = {
  currentStage: null,
  retrievedData: null,
  rerankerData: null,
};

const searchIdParam = 'searchId';

function logNoResults(searchTerm: string) {
  logEvent({
    category: GOOGLE_ANALYTICS_EVENT_CATEGORY,
    action: 'No results returned',
    label: searchTerm,
    value: 0,
  });
}

const TableToolSearchPage: NextPage<TableToolSearchPageProps> = ({
  latestReleaseVersion,
  publicationSummary,
}) => {
  const router = useRouter();

  const [searchedTerm, setSearchedTerm] = useState<string | null>(null);
  const [pipelineData, setPipelineData] =
    useState<SearchPipelineData>(initialPipelineData);
  const [outcome, setOutcome] = useState<SearchOutcome | null>(null);
  const [isRestored, setIsRestored] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [searchFormKey, setSearchFormKey] = useState(0);

  const abortControllerRef = useRef<AbortController | null>(null);
  const hasReadSearchIdRef = useRef(false);
  // The search ID in the URL, as last read or set by the page.
  const urlSearchIdRef = useRef<string | undefined>(undefined);

  const cacheIdentity = {
    publicationId: publicationSummary.id,
    releaseVersionId: latestReleaseVersion.id,
  };

  /**
   * Set or remove the search ID in the URL, keeping other query
   * parameters and the fragment, without reloading or scrolling.
   */
  const replaceSearchId = (searchId: string | undefined) => {
    urlSearchIdRef.current = searchId;

    // Fragment-only navigation (e.g. skip links) doesn't go through
    // the Next router, so take the fragment from the current location.
    const [pathAndQuery] = router.asPath.split('#');
    const url = new URL(pathAndQuery, window.location.origin);

    if ((url.searchParams.get(searchIdParam) ?? undefined) === searchId) {
      return;
    }

    if (searchId) {
      url.searchParams.set(searchIdParam, searchId);
    } else {
      url.searchParams.delete(searchIdParam);
    }

    router.replace(
      `${url.pathname}${url.search}${window.location.hash}`,
      undefined,
      { shallow: true, scroll: false },
    );
  };

  /**
   * Show the cached search with the given ID, replacing the current
   * search, or show an empty form if it can't be restored.
   *
   * @returns whether the search was restored.
   */
  const showCachedSearch = (searchId: string | undefined): boolean => {
    abortControllerRef.current?.abort();
    urlSearchIdRef.current = searchId;

    const cachedSearch = searchId
      ? tableToolSearchCache.get(searchId, cacheIdentity)
      : undefined;

    setPipelineData(initialPipelineData);
    setError(null);
    setSearchedTerm(cachedSearch?.query ?? null);
    setOutcome(cachedSearch?.outcome ?? null);
    setIsRestored(!!cachedSearch);
    setSearchFormKey(key => key + 1);

    return !!cachedSearch;
  };

  // Restore the search identified by the URL on mount.
  useEffect(() => {
    if (!router.isReady || hasReadSearchIdRef.current) {
      return;
    }

    hasReadSearchIdRef.current = true;

    const searchId = router.query[searchIdParam];

    if (searchId === undefined) {
      return;
    }

    if (typeof searchId !== 'string' || !showCachedSearch(searchId)) {
      replaceSearchId(undefined);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [router.isReady]);

  // Show the search identified by the URL after Back or Forward navigation.
  // Next keeps the page mounted when the history entry is for the same page,
  // e.g. one added by following an in-page link to a result.
  useEffect(() => {
    const handlePopState = () => {
      const searchId =
        new URLSearchParams(window.location.search).get(searchIdParam) ??
        undefined;

      // In-page links add history entries with the same search ID.
      if (searchId === urlSearchIdRef.current) {
        return;
      }

      // An ID that can't be restored is left in the URL rather than
      // replacing it while Next is still handling the navigation.
      showCachedSearch(searchId);
    };

    window.addEventListener('popstate', handlePopState);

    return () => {
      window.removeEventListener('popstate', handlePopState);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [publicationSummary.id, latestReleaseVersion.id]);

  // Abort any in-progress search when navigating away. The page stays
  // mounted while the next page loads, and the search replacing the URL
  // when it finishes would cancel that navigation. The page's own URL
  // replacements are shallow, so they're ignored.
  useEffect(() => {
    const handleRouteChangeStart = (
      _url: string,
      { shallow }: { shallow: boolean },
    ) => {
      if (!shallow) {
        abortControllerRef.current?.abort();
      }
    };

    router.events.on('routeChangeStart', handleRouteChangeStart);

    return () => {
      router.events.off('routeChangeStart', handleRouteChangeStart);
    };
  }, [router.events]);

  // Abort any in-progress search on unmount.
  useEffect(() => {
    return () => {
      abortControllerRef.current?.abort();
    };
  }, []);

  const handleSearchSubmit = async (searchTerm: string) => {
    const trimmedSearchTerm = searchTerm.trim();

    // Allow the same search to be retried only if it failed.
    if (!trimmedSearchTerm || (searchedTerm === trimmedSearchTerm && !error)) {
      return;
    }

    abortControllerRef.current?.abort();

    const abortController = new AbortController();
    abortControllerRef.current = abortController;

    const finishSearch = (searchOutcome: SearchOutcome) => {
      // Close the stream.
      abortController.abort();

      setPipelineData(initialPipelineData);
      setOutcome(searchOutcome);

      const searchId = tableToolSearchCache.save(cacheIdentity, {
        query: trimmedSearchTerm,
        outcome: searchOutcome,
      });

      if (searchId) {
        replaceSearchId(searchId);
      }
    };

    setPipelineData({
      ...initialPipelineData,
      currentStage: PipelineStage.CONNECTING,
    });
    setOutcome(null);
    setIsRestored(false);
    setSearchedTerm(trimmedSearchTerm);
    setError(null);

    // Stop a refresh from restoring the previous
    // search while this one is in progress.
    replaceSearchId(undefined);

    logEvent({
      category: GOOGLE_ANALYTICS_EVENT_CATEGORY,
      action: 'Search submitted',
      label: trimmedSearchTerm,
    });

    try {
      await tableToolSearchService.postSearchStream(
        {
          userQuery: trimmedSearchTerm,
          publicationId: publicationSummary.id,
        },
        {
          signal: abortController.signal,
          onMessage: message => {
            if (abortController.signal.aborted) {
              return;
            }

            setError(null);

            switch (message.stage) {
              case PipelineStage.RETRIEVED: {
                const { data } = message;

                // Abort early if there are no results.
                if (data.datasets.length === 0) {
                  logNoResults(trimmedSearchTerm);
                  finishSearch({ kind: 'noResults' });
                  return;
                }

                setPipelineData(prev => ({
                  ...prev,
                  currentStage: message.stage,
                  retrievedData: data,
                }));
                return;
              }
              case PipelineStage.RERANKER: {
                const { data } = message;

                // Abort early if there are no results.
                if (data.datasets.length === 0) {
                  logNoResults(trimmedSearchTerm);
                  finishSearch({ kind: 'noResults' });
                  return;
                }

                setPipelineData(prev => ({
                  ...prev,
                  currentStage: message.stage,
                  rerankerData: data,
                }));
                return;
              }
              case PipelineStage.COMPLETE: {
                const { datasets } = message.data;

                logEvent({
                  category: GOOGLE_ANALYTICS_EVENT_CATEGORY,
                  action: datasets.length
                    ? 'Results returned.'
                    : 'No results returned',
                  label: trimmedSearchTerm,
                  value: datasets.length,
                });
                finishSearch(
                  datasets.length
                    ? { kind: 'results', datasets }
                    : { kind: 'noResults' },
                );
                return;
              }
              default:
                setPipelineData(prev => ({
                  ...prev,
                  currentStage: message.stage,
                }));
            }
          },
          onRetriableError: errorMessage => {
            setError(errorMessage);
          },
        },
      );
    } catch (err) {
      // Ignore user-triggered aborts
      if (err instanceof Error && err.name === 'AbortError') return;

      logger.error(err);

      if (err instanceof FatalError) {
        setError(`Search failed: ${err.message}. Please try again later.`);
      } else if (err instanceof Error) {
        setError(err.message);
      } else {
        setError(
          'An unexpected system error occurred. Please try again later.',
        );
      }
    }
  };

  const { currentStage } = pipelineData;

  // Restored searches aren't announced, as they were already
  // announced when the search originally completed.
  let screenReaderMessage: string | null = null;

  if (outcome) {
    if (outcome.kind === 'results' && !isRestored) {
      screenReaderMessage = PipelineStageLabels[PipelineStage.COMPLETE];
    }
  } else if (currentStage) {
    screenReaderMessage = PipelineStageLabels[currentStage];
  }

  return (
    <Page
      title={`Search statistics - ${publicationSummary.title}`}
      description={`Search statistics in ${publicationSummary.title.toLocaleLowerCase()} using natural language`}
      breadcrumbs={[
        { name: 'Table tool', link: `/data-tables/${publicationSummary.slug}` },
      ]}
      pageTitleComponent={
        <>
          <PublishingOrganisations
            publishingOrganisations={
              latestReleaseVersion.publishingOrganisations
            }
          />
          <div className="dfe-flex govuk-!-margin-bottom-8">
            <FullPageTitle
              caption={latestReleaseVersion.title}
              summary={publicationSummary.summary}
              title={publicationSummary.title}
            />
          </div>
        </>
      }
      width="wide"
    >
      <div className="govuk-grid-row govuk-!-margin-bottom-4">
        <div className="govuk-grid-column-two-thirds">
          <SearchForm
            key={searchFormKey}
            label="Search these statistics"
            hint={`Use natural language to search for statistics relating to ${publicationSummary.title}.`}
            value={searchedTerm ?? ''}
            onSubmit={searchTerm => {
              handleSearchSubmit(searchTerm);
            }}
          />
          <a href="#searchResults" className="govuk-skip-link">
            Skip to results
          </a>
          <Details
            className="govuk-!-margin-top-3 govuk-!-margin-bottom-4"
            summary="Help and example searches"
          >
            <p>
              Use phrases to find the statistics you are looking for such as:
            </p>
            <ul>
              <li>Show results for science</li>
              <li>Compare subjects</li>
              <li>Filter by North West</li>
              <li>Show me English results from 2024</li>
            </ul>
            <p>
              You can preview results and also filter results further to help
              you find something specific
            </p>
          </Details>
        </div>
      </div>

      <div
        className="govuk-grid-row govuk-!-margin-bottom-4 govuk-!-margin-top-8"
        id="searchResults"
      >
        {error ? (
          <div className="govuk-grid-column-two-thirds">
            <ErrorMessage announceError>{error}</ErrorMessage>
          </div>
        ) : (
          <>
            {screenReaderMessage && (
              <ScreenReaderMessage message={screenReaderMessage} />
            )}

            {outcome?.kind === 'noResults' && (
              <div
                className="govuk-grid-column-two-thirds"
                role={isRestored ? undefined : 'alert'}
              >
                <WarningMessage>
                  We couldn't find any results for your search. <br />
                  Please make sure your query is relevant to{' '}
                  {publicationSummary.title}
                </WarningMessage>
              </div>
            )}

            {outcome?.kind === 'results' && (
              <>
                <PageNav
                  items={outcome.datasets.map(dataset => ({
                    id: `result-${dataset.fileId}`,
                    text: dataset.title,
                  }))}
                  heading="Search results"
                />
                <div className="govuk-grid-column-two-thirds">
                  <ul className="govuk-list">
                    {outcome.datasets.map(dataset => (
                      <TableToolSearchFinalResult
                        key={dataset.fileId}
                        dataset={dataset}
                        onClick={() => {
                          logEvent({
                            category: GOOGLE_ANALYTICS_EVENT_CATEGORY,
                            action: 'View and edit table clicked',
                            label: `${dataset.title}. Search: ${searchedTerm}`,
                          });
                        }}
                        releaseVersionSummary={latestReleaseVersion}
                      />
                    ))}
                  </ul>
                </div>
              </>
            )}

            {!outcome && currentStage && (
              <div className="govuk-grid-column-two-thirds">
                <h2 className="govuk-heading-m">
                  {PipelineStageLabels[currentStage]}
                </h2>

                {currentStage === PipelineStage.STARTING && (
                  <InsetText>Analysing "{searchedTerm}"</InsetText>
                )}

                {currentStage === PipelineStage.RETRIEVED &&
                  pipelineData.retrievedData?.datasets && (
                    <ul className="govuk-list govuk-list--spaced">
                      {pipelineData.retrievedData.datasets.map(dataset => (
                        <TableToolSearchShortlistedResult
                          key={dataset.title}
                          title={dataset.title}
                          relevance={dataset.relevanceScore}
                        />
                      ))}
                    </ul>
                  )}

                {currentStage === PipelineStage.RERANKER &&
                  pipelineData.rerankerData?.datasets && (
                    <ul className="govuk-list govuk-list--spaced">
                      {pipelineData.rerankerData.datasets.map(dataset => (
                        <TableToolSearchShortlistedResult
                          key={dataset.title}
                          title={dataset.title}
                          relevance={dataset.relevanceScore}
                        />
                      ))}
                    </ul>
                  )}

                <LoadingSpinner text="Processing request" hideText size="lg" />
              </div>
            )}
          </>
        )}
      </div>
    </Page>
  );
};

export const getServerSideProps: GetServerSideProps<
  TableToolSearchPageProps
> = async ({ query }) => {
  if (getPublicEnv('APP_ENV') === 'Production' && query.prototype !== 'true') {
    return {
      notFound: true,
    };
  }

  const { publicationSlug = '' } = query as Dictionary<string>;

  if (!publicationSlug) {
    return {
      notFound: true,
    };
  }

  const publicationSummary =
    await publicationService.getPublicationSummary(publicationSlug);

  const latestReleaseVersion =
    await publicationService.getReleaseVersionSummary(
      publicationSlug,
      publicationSummary.latestRelease.slug,
    );
  return {
    props: {
      publicationSummary,
      latestReleaseVersion,
    },
  };
};

export default TableToolSearchPage;
