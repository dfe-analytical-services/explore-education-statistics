/* eslint-disable no-console */
import { check } from 'k6';
import getStandardOptions from '../../configuration/options';
import testPageAndDataUrls, {
  getDehydratedQueryResults,
  getPrefetchRequestConfig,
  PublicPageSetupData,
  setupPublicPageTest,
} from './utils/publicPageTest';

type SetupData = PublicPageSetupData & {
  dataUrls: string[];
};

const numberOfSearchResultsToPrefetch = 4;

const excludeDataUrls = __ENV.EXCLUDE_DATA_REQUESTS?.toLowerCase() === 'true';

const expectedTitle = 'Explore our education statistics';

export const options = getStandardOptions();

const name = 'dataCataloguePageDirect.test.ts';

export function setup(): SetupData {
  const { buildId, response } = setupPublicPageTest(name);

  const dataUrls = excludeDataUrls ? [] : getDataUrls(buildId);

  return {
    buildId,
    response,
    dataUrls,
  };
}

const performTest = ({ buildId, dataUrls }: SetupData) =>
  testPageAndDataUrls({
    buildId,
    mainPageUrl: {
      url: `/data-catalogue`,
      prefetch: false,
      successCheck: response =>
        check(response, {
          'response code was 200': ({ status }) => status === 200,
          'response should have contained body': ({ body }) => body != null,
          'response contains expected title': res =>
            res.html().text().includes(expectedTitle),
        }),
    },
    dataUrls: dataUrls.map(getPrefetchRequestConfig),
  });

/**
 * This function collects the NextJS prefetch URLs that are fired by the top data sets in the search results
 * being in the viewport on page load.  It finds these from the default data set search results that the page
 * fetches server-side, and builds the data URLs from there.
 */
function getDataUrls(buildId: string): string[] {
  const dataSets = getDehydratedQueryResults<{
    publication: {
      slug: string;
    };
    release: {
      slug: string;
    };
  }>({
    buildId,
    pagePath: '/data-catalogue',
    queryKeyName: 'listDataSets',
  });

  const topSearchResultDataSets = dataSets.slice(
    0,
    Math.min(numberOfSearchResultsToPrefetch, dataSets.length),
  );

  // The prefetch URLs for each data set actually fetch details about their owning releases rather than the
  // data sets themselves.
  const dataUrls = topSearchResultDataSets.map(
    r =>
      `/find-statistics/${r.publication.slug}/${r.release.slug}.json?publication=${r.publication.slug}&release=${r.release.slug}`,
  );

  console.log(`Found data URLs: \n\n${dataUrls.join('\n')}`);

  return dataUrls;
}

export default performTest;
