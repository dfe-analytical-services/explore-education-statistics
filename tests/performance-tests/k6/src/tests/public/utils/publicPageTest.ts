/* eslint-disable no-console */
import { Counter, Trend } from 'k6/metrics';
import http, { RefinedResponse, ResponseType } from 'k6/http';
import { Options } from 'k6/options';
import execution from 'k6/execution';
import { check, fail } from 'k6';
import getEnvironmentAndUsersFromFile from '../../../utils/environmentAndUsers';
import loggingUtils from '../../../utils/loggingUtils';
import grafanaService from '../../../utils/grafanaService';
import { stringifyWithoutNulls } from '../../../utils/utils';
import {
  publicPageDataRequestFailureCount,
  publicPageDataRequestDuration,
  publicPageDataRequestSuccessCount,
  publicPageMainRequestDuration,
  publicPageMainRequestFailureCount,
  publicPageMainRequestSuccessCount,
  publicPageOverallRequestsDuration,
  publicPageOverallRequestsSuccessCount,
  publicPageOverallRequestsFailureCount,
  publicPageOverallDataRequestsSuccessCount,
  publicPageOverallDataRequestsDuration,
} from './publicPageMetrics';
import { errorRate } from '../../../configuration/commonMetrics';

const environmentAndUsers = getEnvironmentAndUsersFromFile(
  __ENV.TEST_ENVIRONMENT,
);

const useCdn = __ENV.USE_CDN?.toLowerCase() === 'true';
const excludeDataUrls = __ENV.EXCLUDE_DATA_REQUESTS?.toLowerCase() === 'true';

export interface PublicPageSetupData {
  buildId: string;
  response: RefinedResponse<ResponseType | undefined>;
}

export function setupPublicPageTest(name: string): PublicPageSetupData {
  loggingUtils.logDashboardUrls();

  console.log(
    `Getting buildId from page ${environmentAndUsers.environment.publicUrl}`,
  );

  const response = http.get(environmentAndUsers.environment.publicUrl);
  const regexp = /"buildId":"([-0-9a-zA-Z_]*)"/g;
  const buildIdMatches = regexp.exec(response.body as string);

  if (!buildIdMatches || buildIdMatches.length === 0) {
    fail(
      `Could not determine Next.JS buildId from page ${environmentAndUsers.environment.publicUrl}`,
    );
  }

  const buildId = buildIdMatches[1];
  console.log(`Found buildId ${buildId}`);

  logTestStart(execution.test.options, name);

  grafanaService.testStart({
    name,
    config: execution.test.options,
  });

  return {
    buildId,
    response,
  };
}

/**
 * Gets the results of a React Query query that a page prefetched server-side,
 * from the dehydrated state in the page's Next.js data JSON.
 *
 * The query is matched by the first element of its query key rather than by
 * its position, as a page can prefetch several queries.
 */
export function getDehydratedQueryResults<TResult>({
  buildId,
  pagePath,
  queryKeyName,
}: {
  buildId: string;
  pagePath: string;
  queryKeyName: string;
}): TResult[] {
  const url = `${environmentAndUsers.environment.publicUrl}/_next/data/${buildId}${pagePath}.json`;

  console.log(`Getting dehydrated '${queryKeyName}' query results from ${url}`);

  const queries = http.get(url).json('pageProps.dehydratedState.queries') as {
    queryKey: unknown[];
    state: { data?: { results?: TResult[] } };
  }[];

  const query = queries?.find(q => q.queryKey[0] === queryKeyName);

  if (!query?.state.data?.results) {
    fail(`Could not find results of query '${queryKeyName}' at ${url}`);
  }

  return query.state.data.results;
}

function logTestStart(config: Options, name: string) {
  console.log(
    `Starting test ${name}, with configuration:\n\n${stringifyWithoutNulls(
      config,
    )}\n\n`,
  );
}

const testPageAndDataUrls = ({
  mainPageUrl,
  dataUrls,
  buildId,
}: PublicPageTestConfig & { buildId?: string }) => {
  const overallStartTime = Date.now();

  try {
    if (mainPageUrl) {
      testRequest({
        ...mainPageUrl,
        successCounter: publicPageMainRequestSuccessCount,
        failureCounter: publicPageMainRequestFailureCount,
        durationTrend: publicPageMainRequestDuration,
      });
    }

    if (!excludeDataUrls && dataUrls && dataUrls.length > 0) {
      const dataRequestsStartTime = Date.now();

      dataUrls?.forEach(dataUrl => {
        testRequest({
          ...dataUrl,
          url: `/_next/data/${buildId}${dataUrl.url}`,
          successCounter: publicPageDataRequestSuccessCount,
          failureCounter: publicPageDataRequestFailureCount,
          durationTrend: publicPageDataRequestDuration,
        });
      });

      publicPageOverallDataRequestsDuration.add(
        Date.now() - dataRequestsStartTime,
      );
      publicPageOverallDataRequestsSuccessCount.add(1);
    }

    publicPageOverallRequestsDuration.add(Date.now() - overallStartTime);
    publicPageOverallRequestsSuccessCount.add(1);
  } catch (error) {
    publicPageOverallRequestsFailureCount.add(1);
    throw error;
  }
};

function testRequest({
  url,
  prefetch,
  successCheck,
  successCounter,
  failureCounter,
  durationTrend,
}: PublicPageTestUrlConfigWithMetrics) {
  const absoluteUrl = useCdn
    ? `${environmentAndUsers.environment.publicCdnUrl}${url}`
    : `${environmentAndUsers.environment.publicUrl}${url}`;

  const startTime = Date.now();
  let response;
  let successfulRequest = false;

  try {
    response = http.get(absoluteUrl, {
      headers: prefetch
        ? {
            'x-nextjs-data': '1',
            'x-middleware-prefetch': '1',
            purpose: 'prefetch',
          }
        : {},
    });

    durationTrend.add(Date.now() - startTime);

    if (!response || response.status === 0) {
      console.error(
        `Transport error: url=${url} error=${response && response.error} code=${
          response && response.error_code
        }`,
      );
    } else {
      successfulRequest = successCheck(response);
    }
  } catch (e) {
    failureCounter.add(1);
    errorRate.add(1);
    fail(`Failure to get page at url ${absoluteUrl}:\n\n${String(e)}`);
  }

  if (successfulRequest) {
    successCounter.add(1);
  } else {
    failureCounter.add(1);
    errorRate.add(1);
    fail(
      `Failure to get page at url ${absoluteUrl}.\nGot response code ${response.status}`,
    );
  }
}

export function getPagePropsRequestConfig(
  url: string,
): PublicPageTestUrlConfig {
  return {
    url,
    prefetch: false,
    successCheck: response =>
      check(response, {
        'response code was 200': ({ status }) => status === 200,
        'response should have contained body': ({ body }) => body != null,
        'response contains pageProps': res => res.json('pageProps') != null,
      }),
  };
}

export function getPrefetchRequestConfig(url: string): PublicPageTestUrlConfig {
  return {
    url,
    prefetch: true,
    successCheck: response =>
      check(response, {
        'response code was 200': ({ status }) => status === 200,
        'body was empty JSON': ({ body }) => body === '{}',
      }),
  };
}

export interface PublicPageTestConfig {
  mainPageUrl?: PublicPageTestUrlConfig;
  dataUrls?: PublicPageTestUrlConfig[];
}

export interface PublicPageTestUrlConfig {
  url: string;
  prefetch: boolean;
  successCheck: (
    response: RefinedResponse<ResponseType | undefined>,
  ) => boolean;
}

type PublicPageTestUrlConfigWithMetrics = PublicPageTestUrlConfig & {
  successCounter: Counter;
  failureCounter: Counter;
  durationTrend: Trend;
};

export default testPageAndDataUrls;
