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

const name = 'findStatisticsPage.test.ts';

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
      url: `/find-statistics`,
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

function getDataUrls(buildId: string): string[] {
  const publications = getDehydratedQueryResults<{
    slug: string;
    latestReleaseSlug: string;
  }>({
    buildId,
    pagePath: '/find-statistics',
    queryKeyName: 'listPublications',
  });

  const topSearchResultPublications = publications.slice(
    0,
    Math.min(numberOfSearchResultsToPrefetch, publications.length),
  );

  const dataUrls = topSearchResultPublications.map(
    p =>
      `/find-statistics/${p.slug}/${p.latestReleaseSlug}.json?publication=${p.slug}&release=${p.latestReleaseSlug}`,
  );

  console.log(`Found data URLs: \n\n${dataUrls.join('\n')}`);

  return dataUrls;
}

export default performTest;
