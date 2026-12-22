import BackToTopLink from '@common/components/BackToTopLink';
import ButtonText from '@common/components/ButtonText';
import { useTenant } from '@common/contexts/TenantContext';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import RelatedInformation from '@common/components/RelatedInformation';
import ScreenReaderMessage from '@common/components/ScreenReaderMessage';
import VisuallyHidden from '@common/components/VisuallyHidden';
import WarningMessage from '@common/components/WarningMessage';
import useCopySuccess from '@common/hooks/useCopySuccess';
import { useMobileMedia } from '@common/hooks/useMedia';
import {
  ReleaseType,
  releaseTypes as statisticsReleaseTypes,
} from '@common/services/types/releaseType';
import getAsArray from '@common/utils/getAsArray';
import locationLevelsMap, {
  GeographicLevelCode,
  geographicLevelCodesMap,
} from '@common/utils/locationLevelsMap';
import FilterResetButton from '@frontend/components/FilterResetButton';
import FiltersMobile from '@frontend/components/FiltersMobile';
import Link from '@frontend/components/Link';
import Page from '@frontend/components/Page';
import Pagination from '@frontend/components/Pagination';
import { RadioOption } from '@common/components/form/FormRadioGroup';
import DataSetFileSummary from '@frontend/modules/data-catalogue/components/DataSetFileSummary';
import PublicationResultSummary from '@frontend/modules/find-statistics/components/PublicationResultSummary';
import { SearchDataSortOption } from '@frontend/modules/search-data/utils/searchDataSortOptions';
import DataSetsGuidanceModal from '@frontend/modules/search-data/components/DataSetsGuidanceModal';
import SearchDataFilters from '@frontend/modules/search-data/components/SearchDataFilters';
import SearchDataSearchForm from '@frontend/modules/search-data/components/SearchDataSearchForm';
import StatisticalReleasesGuidanceModal from '@frontend/modules/search-data/components/StatisticalReleasesGuidanceModal';
import styles from '@frontend/modules/search-data/SearchDataPage.module.scss';
import { getParamsFromQuery } from '@frontend/modules/search-data/utils/createDataSetListRequest';
import getLegacyDataCatalogueQuery from '@frontend/modules/search-data/utils/getLegacyDataCatalogueQuery';
import {
  SearchDataFilter,
  searchDataFilters,
} from '@frontend/modules/search-data/utils/searchDataFilters';
import azureDataSetQueries from '@frontend/queries/azureDataSetQueries';
import azurePublicationQueries from '@frontend/queries/azurePublicationQueries';
import organisationQueries from '@frontend/queries/organisationQueries';
import publicationQueries from '@frontend/queries/publicationQueries';
import themeQueries from '@frontend/queries/themeQueries';
import { DataSetType } from '@frontend/services/dataSetFileService';
import { logEvent } from '@frontend/services/googleAnalyticsService';
import {
  dehydrate,
  keepPreviousData,
  noop,
  QueryClient,
  useQuery,
} from '@tanstack/react-query';
import classNames from 'classnames';
import compact from 'lodash/compact';
import omit from 'lodash/omit';
import { GetServerSideProps, NextPage } from 'next';
import { useRouter } from 'next/router';
import { ParsedUrlQuery, stringify } from 'querystring';
import { useState } from 'react';

const publicationsSearchPath = '/find-statistics';
const dataSetsSearchPath = '/data-catalogue';

// A release filter limits results to one release, so changes to these
// filters would have no effect. Changing them removes the release filter.
const releaseOverriddenFilters: string[] = ['themeId', 'publicationId'];

export interface SearchDataPageQuery {
  dataSetType?: DataSetType;
  geographicLevel?: GeographicLevelCode | GeographicLevelCode[];
  latestOnly?: string;
  organisationId?: string | string[];
  page?: number;
  publicationId?: string | string[];
  releaseType?: ReleaseType | ReleaseType[];
  /**
   * Not exposed as a user-selectable filter. Set by links to the data sets
   * of a specific release version, e.g. from a release's explore data page.
   */
  releaseVersionId?: string;
  search?: string;
  sortBy?: SearchDataSortOption;
  themeId?: string | string[];
}

/**
 * Both searches run so each tab can show its result count, but only the
 * active tab's search is paged. The inactive tab's search drops `page` so
 * paging through one tab doesn't refetch the other, and it matches the
 * query that tab is opened with (the tab links also drop `page`).
 */
function getSearchQueries(
  query: ParsedUrlQuery,
  isPublicationsSearch: boolean,
): { publicationsQuery: ParsedUrlQuery; dataSetsQuery: ParsedUrlQuery } {
  const unpagedQuery = omit(query, 'page');

  return isPublicationsSearch
    ? { publicationsQuery: query, dataSetsQuery: unpagedQuery }
    : { publicationsQuery: unpagedQuery, dataSetsQuery: query };
}

const SearchDataPage: NextPage = () => {
  const {
    service: { subjectMidSentence },
  } = useTenant();
  const defaultPageTitle = `Explore our ${subjectMidSentence} statistics`;

  const router = useRouter();
  const { isMedia: isMobileMedia } = useMobileMedia();

  const [pageTitle, setPageTitle] = useState<string>(defaultPageTitle);
  const [isLinkCopied, showLinkCopied] = useCopySuccess();

  const isPublicationsSearch = router.pathname === publicationsSearchPath;

  const analyticsCategory = isPublicationsSearch
    ? 'Find statistics and data'
    : 'Data catalogue';
  const analyticsResultsName = isPublicationsSearch
    ? 'Publications'
    : 'Data sets';

  const { publicationsQuery, dataSetsQuery } = getSearchQueries(
    router.query,
    isPublicationsSearch,
  );

  const {
    data: dataSetsData,
    isError: isDataSetsError,
    isFetching: isDataSetsFetching,
    isLoading: isDataSetsLoading,
  } = useQuery({
    ...azureDataSetQueries.list(dataSetsQuery),
    placeholderData: keepPreviousData,
    refetchOnWindowFocus: false,
    staleTime: 60000,
  });

  const {
    data: publicationsData,
    isError: isPublicationsError,
    isFetching: isPublicationsFetching,
    isLoading: isPublicationsLoading,
  } = useQuery({
    ...azurePublicationQueries.listStatisticalReleases(publicationsQuery),
    placeholderData: keepPreviousData,
    refetchOnWindowFocus: false,
    staleTime: 60000,
  });

  const { data: organisations = [] } = useQuery({
    ...organisationQueries.list(),
    staleTime: Infinity,
  });

  const { data: themes = [] } = useQuery({
    ...themeQueries.list(),
    staleTime: Infinity,
  });

  const { data: publicationTree = [] } = useQuery({
    ...publicationQueries.getPublicationTree({
      filter: 'DataCatalogue',
    }),
    staleTime: Infinity,
  });

  const { paging: dataSetsPaging, results: dataSets = [] } = dataSetsData ?? {};

  const { paging: publicationsPaging, results: publications = [] } =
    publicationsData ?? {};

  const {
    page: pagePublications,
    totalPages: totalPagesPublications,
    totalResults: totalResultsPublications = 0,
  } = publicationsPaging ?? {};

  const {
    page: pageDataSets,
    totalPages: totalPagesDataSets,
    totalResults: totalResultsDataSets = 0,
  } = dataSetsPaging ?? {};

  const page = isPublicationsSearch ? pagePublications : pageDataSets;
  const totalPages = isPublicationsSearch
    ? totalPagesPublications
    : totalPagesDataSets;
  const totalResults = isPublicationsSearch
    ? totalResultsPublications
    : totalResultsDataSets;

  const {
    dataSetType,
    geographicLevels,
    latestOnly,
    organisationIds,
    publicationIds,
    releaseTypes,
    releaseVersionId,
    search,
    sortBy,
    themeIds,
  } = getParamsFromQuery(router.query);

  const organisationOptions = organisations.map(organisation => {
    return {
      label: organisation.title,
      value: organisation.id,
    };
  });

  const themeOptions = themes.map(theme => {
    return {
      label: theme.title,
      value: theme.id,
    };
  });

  const releaseTypeOptions = Object.keys(statisticsReleaseTypes).map(type => {
    return {
      label: statisticsReleaseTypes[type as ReleaseType],
      value: type,
    };
  });

  const geographicLevelOptions = Object.values(locationLevelsMap).map(
    location => {
      return {
        label: location.filterLabel,
        value: location.code,
      };
    },
  );

  const selectedOrganisations = organisations.filter(organisation =>
    organisationIds?.includes(organisation.id),
  );
  const selectedThemes = themes.filter(theme => themeIds?.includes(theme.id));
  const selectedReleaseTypes = releaseTypes
    ? getAsArray(releaseTypes)!.map(type => ({
        id: type,
        title: statisticsReleaseTypes[type as ReleaseType],
      }))
    : [];

  const selectedGeographicLevels = geographicLevels
    ? getAsArray(geographicLevels)!
        .map(code => geographicLevelCodesMap[code as GeographicLevelCode])
        .filter(Boolean)
    : [];

  const allPublications = publicationTree.flatMap(theme => theme.publications);
  const selectedPublications = allPublications.filter(publication =>
    publicationIds?.includes(publication.id),
  );

  const isFilteredByRelease = !isPublicationsSearch && !!releaseVersionId;
  // The release title isn't known without an extra request,
  // so take it from the results when there are any.
  const selectedReleaseTitle = dataSets[0]?.release.title ?? 'Selected release';

  const isFilteredByDataSetType =
    !isPublicationsSearch && dataSetType === 'api';
  // Filtering by a release ignores the latest data only filter.
  const isFilteredAllReleases =
    !isPublicationsSearch && !latestOnly && !isFilteredByRelease;
  const isFilteredByGeographicLevel =
    !isPublicationsSearch && selectedGeographicLevels.length > 0;
  const isFilteredByPublicationId =
    !isPublicationsSearch && selectedPublications.length > 0;

  const isFiltered =
    !!search ||
    selectedOrganisations.length > 0 ||
    selectedReleaseTypes.length > 0 ||
    selectedThemes.length > 0 ||
    isFilteredByDataSetType ||
    isFilteredAllReleases ||
    isFilteredByGeographicLevel ||
    isFilteredByPublicationId ||
    isFilteredByRelease;

  const filteredByString = compact(
    [
      search,
      ...selectedOrganisations.map(t => t.title),
      ...selectedThemes.map(t => t.title),
      ...selectedReleaseTypes.map(rt => rt.title),
      isFilteredByGeographicLevel
        ? [...selectedGeographicLevels.map(gl => gl.filterLabel)]
        : undefined,
      isFilteredByPublicationId
        ? [...selectedPublications.map(p => p.title)]
        : undefined,
      isFilteredByRelease ? selectedReleaseTitle : undefined,
      isFilteredByDataSetType ? 'API data sets only' : undefined,
      isFilteredAllReleases ? 'All releases' : undefined,
    ].flat(),
  ).join(', ');

  const sortOptions: RadioOption<SearchDataSortOption>[] = [
    { label: 'Newest', value: 'newest' },
    { label: 'Oldest', value: 'oldest' },
    { label: 'A to Z', value: 'title' },
    ...(search ? [{ label: 'Relevance', value: 'relevance' } as const] : []),
  ];

  const updateQueryParams = async (nextQuery: SearchDataPageQuery) => {
    // When a query param is changed for the first time Next announces the page title,
    // even if it hasn't changed.
    // Set the title here so it's more useful the just announcing the default title.
    // Have to set it before the route change otherwise the previous title will be announced.
    // It won't be reannounced on subsequent query param changes.
    setPageTitle(`${defaultPageTitle} - Search results`);
    await router.push(
      {
        query: { ...nextQuery },
      },
      undefined,
      {
        shallow: true,
      },
    );
  };

  const handleCopyLink = async () => {
    await navigator.clipboard.writeText(window.location.href);
    showLinkCopied();

    logEvent({
      category: analyticsCategory,
      action: 'Copy link clicked',
    });
  };

  const handleSortBy = async (nextSortBy: SearchDataSortOption) => {
    await updateQueryParams({
      ...omit(router.query, 'page'),
      sortBy: nextSortBy,
    });

    logEvent({
      category: analyticsCategory,
      action: `${analyticsResultsName} sorted`,
      label: nextSortBy,
    });
  };

  const multiValueFilters: string[] = [
    'organisationId',
    'themeId',
    'releaseType',
    'geographicLevel',
    'publicationId',
  ];

  const handleBatchChangeFilters = async (
    updates: Record<string, string[]>,
  ) => {
    let newQuery: Record<string, string | string[] | undefined> = {
      ...omit(router.query, 'page'),
    };

    const addedFilters: { filterType: string; value: string }[] = [];
    const removedFilters: { filterType: string; value: string }[] = [];

    // Apply batch updates
    Object.entries(updates).forEach(([key, values]) => {
      const currentValues = getAsArray(router.query[key]) ?? [];

      values
        .filter(value => !currentValues.includes(value))
        .forEach(value => addedFilters.push({ filterType: key, value }));
      currentValues
        .filter(value => !values.includes(value))
        .forEach(value => removedFilters.push({ filterType: key, value }));

      if (values.length === 0) {
        newQuery = omit(newQuery, key);
      } else {
        newQuery[key] = values;
      }
    });

    if (
      [...addedFilters, ...removedFilters].some(({ filterType }) =>
        releaseOverriddenFilters.includes(filterType),
      )
    ) {
      newQuery = omit(newQuery, 'releaseVersionId');
    }

    await updateQueryParams(newQuery as SearchDataPageQuery);

    // Selecting a theme or publication can also deselect related ones,
    // so only log the removals when nothing was added (i.e. the user
    // unticked something) to reflect what the user actually did.
    if (addedFilters.length > 0) {
      addedFilters.forEach(({ filterType, value }) => {
        logEvent({
          category: analyticsCategory,
          action: `${analyticsResultsName} filtered by ${filterType}`,
          label: value,
        });
      });
    } else {
      removedFilters.forEach(({ filterType, value }) => {
        logEvent({
          category: analyticsCategory,
          action: `Reset ${filterType} filter`,
          label: value,
        });
      });
    }
  };

  const handleChangeFilter = async ({
    filterType,
    nextValue,
  }: {
    filterType: SearchDataFilter;
    nextValue: string;
  }) => {
    // 1. If performing a search (by search term), reset sortBy to relevance
    const nextSortBy =
      filterType === 'search' && nextValue.length > 0 ? 'relevance' : sortBy;

    // 2. Start building the new query.
    // We use a Record here so TypeScript allows dynamic key assignments.
    let newQuery: Record<string, string | string[] | undefined> = {
      ...omit(router.query, 'page'),
      sortBy: nextSortBy,
    };

    // Safely grab the current query param and ensure it's an array.
    const currentParam = router.query[filterType] as
      string | string[] | undefined;
    const currentValues = getAsArray(currentParam) ?? [];
    const isMultiValueFilter = multiValueFilters.includes(filterType);
    // Unticking a checkbox or removing a filter tag deselects the value.
    const isRemoval = isMultiValueFilter && currentValues.includes(nextValue);

    // 3. Determine if this filter should be handled as an array (checkboxes) or a single string (radios/selects)
    if (isMultiValueFilter) {
      let updatedValues: string[];
      if (isRemoval) {
        // Remove it if already selected
        updatedValues = currentValues.filter(v => v !== nextValue);
      } else {
        // Add it if not selected
        updatedValues = [...currentValues, nextValue];
      }

      // If the array is empty, wipe it from the URL entirely. Otherwise, set it.
      if (updatedValues.length === 0) {
        newQuery = omit(newQuery, filterType);
      } else {
        newQuery[filterType] = updatedValues;
      }
    } else if (
      nextValue === 'all' &&
      filterType !== 'dataSetType' &&
      filterType !== 'search'
    ) {
      // Wipe the parameter from the URL if 'all' is selected (and it's not the
      // dataSetType value of 'all', or a search for the word 'all')
      newQuery = omit(newQuery, filterType);
    } else {
      // Set the specific single string value
      newQuery[filterType] = nextValue;
    }

    // Latest data only can't apply to a specific release version,
    // so switching to it removes the release filter.
    // Likewise if a theme or publication filter has changed.
    if (
      (filterType === 'latestOnly' && nextValue === 'true') ||
      releaseOverriddenFilters.includes(filterType)
    ) {
      newQuery = omit(newQuery, 'releaseVersionId');
    }

    await updateQueryParams(newQuery as SearchDataPageQuery);

    logEvent({
      category: analyticsCategory,
      action: isRemoval
        ? `Reset ${filterType} filter`
        : `${analyticsResultsName} filtered by ${filterType}`,
      label: nextValue,
    });
  };

  const handleResetFilter = async ({
    filterType,
  }: {
    filterType: SearchDataFilter | 'all';
  }) => {
    // Reset sortBy to newest if removing a search and sorting by relevance
    const nextSortBy = search && sortBy === 'relevance' ? 'newest' : sortBy;

    const newParams =
      filterType === 'all'
        ? {
            ...omit(router.query, 'page', ...searchDataFilters),
            sortBy: nextSortBy,
          }
        : {
            ...omit(router.query, filterType, 'page'),
            sortBy: nextSortBy,
          };
    await updateQueryParams(newParams);

    logEvent({
      category: analyticsCategory,
      action: `Reset ${filterType} filter`,
    });
  };

  const totalResultsMessage = `${totalResults} ${
    totalResults !== 1 ? 'results' : 'result'
  }`;

  const isLoading =
    (!isPublicationsSearch && isDataSetsLoading) ||
    (isPublicationsSearch && isPublicationsLoading);
  const isFetching =
    (!isPublicationsSearch && isDataSetsFetching) ||
    (isPublicationsSearch && isPublicationsFetching);
  const isError =
    (!isPublicationsSearch && isDataSetsError) ||
    (isPublicationsSearch && isPublicationsError);

  return (
    <Page
      title={defaultPageTitle}
      // Don't include the default meta title when filtered to prevent too much screen reader noise.
      includeDefaultMetaTitle={pageTitle === defaultPageTitle}
      metaTitle={pageTitle}
      width="wide"
    >
      <div className="govuk-grid-row">
        <div className="govuk-grid-column-two-thirds">
          <SearchDataSearchForm
            label={isPublicationsSearch ? 'Search releases' : 'Search data'}
            onSubmit={nextValue =>
              handleChangeFilter({ filterType: 'search', nextValue })
            }
            isSearchDataSets={!isPublicationsSearch}
          />
          <a href="#searchResults" className="govuk-skip-link">
            Skip to search results
          </a>

          {isMobileMedia && isFiltered && (
            <ButtonText
              onClick={() => handleResetFilter({ filterType: 'all' })}
              className="govuk-!-margin-top-2"
            >
              Reset filters
            </ButtonText>
          )}
          {/* Using ScreenReaderMessage here as the message is announced twice if have
          aria-live etc on the h2. */}
          <ScreenReaderMessage message={totalResultsMessage} />
        </div>
        <div className="govuk-grid-column-one-third">
          <div className={styles.helpColumn} data-testid="related-info-column">
            <RelatedInformation heading="Help and related information">
              <ul className="govuk-list">
                <li>
                  <StatisticalReleasesGuidanceModal />
                </li>
                <li>
                  <DataSetsGuidanceModal />
                </li>
                <li>
                  <Link to="/glossary">Glossary</Link>
                </li>
              </ul>
            </RelatedInformation>
          </div>
        </div>
      </div>
      <div className="govuk-grid-row">
        <div className="govuk-grid-column-full">
          <nav aria-label="Search mode">
            <ul className={styles.nav}>
              <li>
                <Link
                  to={{
                    pathname: publicationsSearchPath,
                    query: omit(router.query, 'page'),
                  }}
                  shallow
                  unvisited
                  aria-current={isPublicationsSearch ? 'page' : undefined}
                  className={styles.navItemLink}
                >
                  Statistical releases
                  {publicationsPaging && ` (${totalResultsPublications})`}
                </Link>
              </li>
              <li>
                <Link
                  to={{
                    pathname: dataSetsSearchPath,
                    query: omit(router.query, 'page'),
                  }}
                  shallow
                  unvisited
                  aria-current={!isPublicationsSearch ? 'page' : undefined}
                  className={styles.navItemLink}
                >
                  Data sets{dataSetsPaging && ` (${totalResultsDataSets})`}
                </Link>
              </li>
            </ul>
          </nav>
        </div>
      </div>
      <div className="govuk-grid-row">
        <div
          className={classNames([
            'govuk-grid-column-one-third',
            styles.stickyFilters,
          ])}
        >
          {!isMobileMedia && (
            <SearchDataFilters
              dataSetType={dataSetType}
              geographicLevels={geographicLevels}
              geographicLevelOptions={geographicLevelOptions}
              includeDataFilters={!isPublicationsSearch}
              latestOnly={latestOnly && !isFilteredByRelease}
              organisationIds={organisationIds}
              organisationOptions={organisationOptions}
              publicationIds={publicationIds}
              publicationTree={publicationTree}
              releaseTypes={releaseTypes}
              releaseTypeOptions={releaseTypeOptions}
              sortBy={sortBy}
              sortOptions={sortOptions}
              themeIds={themeIds}
              themes={themes}
              themeOptions={themeOptions}
              onChange={handleChangeFilter}
              onChangeBatch={handleBatchChangeFilters}
              onSortChange={handleSortBy}
            />
          )}
        </div>
        <div className="govuk-grid-column-two-thirds">
          {isMobileMedia && (
            <FiltersMobile title="Filter and sort" totalResults={totalResults}>
              <SearchDataFilters
                dataSetType={dataSetType}
                geographicLevels={geographicLevels}
                geographicLevelOptions={geographicLevelOptions}
                includeDataFilters={!isPublicationsSearch}
                latestOnly={latestOnly && !isFilteredByRelease}
                organisationIds={organisationIds}
                organisationOptions={organisationOptions}
                publicationIds={publicationIds}
                publicationTree={publicationTree}
                releaseTypeOptions={releaseTypeOptions}
                releaseTypes={releaseTypes}
                sortBy={sortBy}
                sortOptions={sortOptions}
                themeIds={themeIds}
                themes={themes}
                themeOptions={themeOptions}
                onChange={handleChangeFilter}
                onChangeBatch={handleBatchChangeFilters}
                onSortChange={handleSortBy}
              />
            </FiltersMobile>
          )}

          <h3
            className="govuk-!-margin-top-3 govuk-!-margin-bottom-0"
            data-testid="total-results"
          >
            {totalResultsMessage}
          </h3>
          <div className="dfe-flex dfe-flex-wrap dfe-gap-2 dfe-align-items--center">
            <p className="govuk-!-margin-bottom-0">
              {totalResults ? `Page ${page} of ${totalPages}` : '0 pages'},
              sorted by {sortBy === 'title' ? 'A to Z' : sortBy}
              {isFiltered ? ', filtered by: ' : ''}
            </p>

            {isFiltered && <VisuallyHidden>{filteredByString}</VisuallyHidden>}

            <div className="dfe-flex dfe-flex-wrap dfe-gap-2 dfe-align-items--center">
              {search && (
                <FilterResetButton
                  filterType="Search"
                  name={search}
                  onClick={() => handleResetFilter({ filterType: 'search' })}
                />
              )}

              {selectedThemes.map(theme => (
                <FilterResetButton
                  key={theme.id}
                  filterType="Theme"
                  name={theme.title}
                  onClick={() =>
                    handleChangeFilter({
                      filterType: 'themeId',
                      nextValue: theme.id,
                    })
                  }
                />
              ))}

              {selectedOrganisations.map(organisation => (
                <FilterResetButton
                  key={organisation.id}
                  filterType="Organisation"
                  name={organisation.title}
                  onClick={() =>
                    handleChangeFilter({
                      filterType: 'organisationId',
                      nextValue: organisation.id,
                    })
                  }
                />
              ))}

              {isFilteredByGeographicLevel &&
                selectedGeographicLevels.map(gl => (
                  <FilterResetButton
                    key={gl.code}
                    filterType="Geographic level"
                    name={gl.filterLabel}
                    onClick={() =>
                      handleChangeFilter({
                        filterType: 'geographicLevel',
                        nextValue: gl.code,
                      })
                    }
                  />
                ))}

              {isFilteredByPublicationId &&
                selectedPublications.map(pub => (
                  <FilterResetButton
                    key={pub.id}
                    filterType="Publication"
                    name={pub.title}
                    onClick={() =>
                      handleChangeFilter({
                        filterType: 'publicationId',
                        nextValue: pub.id,
                      })
                    }
                  />
                ))}

              {isFilteredByRelease && (
                <FilterResetButton
                  filterType="Release"
                  name={selectedReleaseTitle}
                  onClick={() =>
                    handleResetFilter({ filterType: 'releaseVersionId' })
                  }
                />
              )}

              {selectedReleaseTypes.map(rt => (
                <FilterResetButton
                  key={rt.id}
                  filterType="Release type"
                  name={rt.title}
                  onClick={() =>
                    handleChangeFilter({
                      filterType: 'releaseType',
                      nextValue: rt.id,
                    })
                  }
                />
              ))}

              {isFilteredByDataSetType && (
                <FilterResetButton
                  filterType="Data set type"
                  name="API"
                  onClick={() =>
                    handleResetFilter({ filterType: 'dataSetType' })
                  }
                />
              )}
              {isFilteredAllReleases && (
                <FilterResetButton
                  filterType="Releases"
                  name="all"
                  onClick={() =>
                    handleResetFilter({ filterType: 'latestOnly' })
                  }
                />
              )}
            </div>

            {isFiltered && (
              <div className="govuk-!-width-full">
                <ButtonText
                  onClick={() => handleResetFilter({ filterType: 'all' })}
                >
                  Clear all filters
                </ButtonText>
              </div>
            )}

            <InsetText className="govuk-!-width-full govuk-!-margin-top-3 govuk-!-margin-bottom-1">
              Bookmark this page or{' '}
              <ButtonText onClick={handleCopyLink}>
                copy the link to the current page
              </ButtonText>{' '}
              to come back to these results.
              <ScreenReaderMessage
                message={isLinkCopied ? 'Link copied to the clipboard' : ''}
              />
            </InsetText>
          </div>

          <LoadingSpinner
            loading={isLoading || isFetching}
            className="govuk-!-margin-top-4"
          >
            {isError ? (
              <WarningMessage>
                Cannot load {isPublicationsSearch ? 'releases' : 'data sets'},
                please try again later.
              </WarningMessage>
            ) : (
              <>
                {totalResults === 0 ? (
                  <div
                    className="govuk-!-margin-top-5 dfe-border-top govuk-!-padding-top-4"
                    id="searchResults"
                  >
                    {isFiltered ? (
                      <>
                        <p className="govuk-!-font-weight-bold">
                          There are no matching results.
                        </p>
                        <p>Improve your search results by:</p>
                        <ul>
                          <li>removing filters</li>
                          <li>double-checking your spelling</li>
                          <li>using fewer keywords</li>
                          <li>searching for something less specific</li>
                        </ul>
                      </>
                    ) : (
                      <p>No data currently published.</p>
                    )}
                  </div>
                ) : (
                  <ul
                    className="govuk-list govuk-!-margin-top-5 dfe-border-top"
                    id="searchResults"
                    data-testid={
                      isPublicationsSearch
                        ? 'publicationsList'
                        : 'data-set-file-list'
                    }
                  >
                    {isPublicationsSearch
                      ? publications.map(pub => (
                          <PublicationResultSummary
                            key={pub.id}
                            publication={pub}
                          />
                        ))
                      : dataSets.map(dataSet => (
                          <DataSetFileSummary
                            key={dataSet.fileId}
                            dataSetFile={dataSet}
                            expandable={false}
                            expanded
                          />
                        ))}
                  </ul>
                )}
              </>
            )}
            {page && !!totalPages && (
              <Pagination
                currentPage={page}
                shallow
                totalPages={totalPages}
                onClick={pageNumber => {
                  // Make sure the page title is updated before the route change,
                  // otherwise the wrong page number is announced.
                  setPageTitle(`${defaultPageTitle} - page ${pageNumber}`);
                  logEvent({
                    category: analyticsCategory,
                    action: `Pagination clicked`,
                    label: `Page ${pageNumber}`,
                  });
                }}
              />
            )}
          </LoadingSpinner>

          {totalResults > 0 && (
            <BackToTopLink className="govuk-!-margin-top-7" />
          )}
        </div>
      </div>
    </Page>
  );
};

export const getServerSideProps: GetServerSideProps = async ({
  query,
  resolvedUrl,
}) => {
  const isPublicationsSearch =
    resolvedUrl.split('?')[0] === publicationsSearchPath;

  if (!isPublicationsSearch) {
    const legacyQuery = getLegacyDataCatalogueQuery(query);

    if (legacyQuery) {
      const queryString = stringify(legacyQuery);
      return {
        redirect: {
          destination: queryString
            ? `${dataSetsSearchPath}?${queryString}`
            : dataSetsSearchPath,
          permanent: true,
        },
      };
    }
  }

  const { publicationsQuery, dataSetsQuery } = getSearchQueries(
    query,
    isPublicationsSearch,
  );

  const queryClient = new QueryClient();

  await Promise.all([
    // Fetch both searches so the result count can be shown on each tab.
    queryClient
      .query(azurePublicationQueries.listStatisticalReleases(publicationsQuery))
      .catch(noop),
    queryClient.query(azureDataSetQueries.list(dataSetsQuery)).catch(noop),
    isPublicationsSearch
      ? queryClient.query(themeQueries.list()).catch(noop)
      : queryClient
          .query(
            publicationQueries.getPublicationTree({
              filter: 'DataCatalogue',
            }),
          )
          .catch(noop),
    queryClient.query(organisationQueries.list()).catch(noop),
  ]);

  return {
    props: {
      dehydratedState: dehydrate(queryClient),
    },
  };
};

export default SearchDataPage;
