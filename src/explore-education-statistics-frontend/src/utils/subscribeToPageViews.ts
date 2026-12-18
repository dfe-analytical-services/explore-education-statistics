import { NextRouter } from 'next/router';

/**
 * Query parameters that are left out of tracked page views. Shallow
 * route changes that only change these don't count as page views.
 */
export const untrackedQueryParams = [
  // Only used to identify locally cached table tool search results.
  'searchId',
];

function hasUntrackedParams(url: URL): boolean {
  return untrackedQueryParams.some(param => url.searchParams.has(param));
}

/**
 * @returns the URL without any {@link untrackedQueryParams}. URLs without
 * them are returned as they are, so other parameters' encoding isn't changed.
 */
function getPageViewUrl(url: URL): URL {
  const pageViewUrl = new URL(url);

  if (hasUntrackedParams(url)) {
    untrackedQueryParams.forEach(param =>
      pageViewUrl.searchParams.delete(param),
    );
  }

  return pageViewUrl;
}

/**
 * @returns the URL's tracked query parameters, normalised so they
 * can be compared regardless of how they're encoded.
 */
function getTrackedQuery(url: URL): string {
  const params = new URLSearchParams(url.search);

  untrackedQueryParams.forEach(param => params.delete(param));

  return params.toString();
}

export default function subscribeToPageViews(
  events: NextRouter['events'],
  trackPageView: (uri: string) => void,
): () => void {
  let previousUrl = new URL(window.location.href);

  const track = (url: URL) => {
    trackPageView(`${url.pathname}${url.search}${url.hash}`);
  };

  track(getPageViewUrl(previousUrl));

  const handleRouteChange = (
    uri: string,
    { shallow }: { shallow: boolean },
  ) => {
    const nextUrl = new URL(uri, window.location.origin);

    // Native anchor links don't emit routeChangeComplete, so the hash
    // may also have changed since the previous tracked navigation.
    const isUntrackedParamsOnlyChange =
      (hasUntrackedParams(previousUrl) || hasUntrackedParams(nextUrl)) &&
      previousUrl.search !== nextUrl.search &&
      previousUrl.pathname === nextUrl.pathname &&
      getTrackedQuery(previousUrl) === getTrackedQuery(nextUrl);

    previousUrl = nextUrl;

    if (shallow && isUntrackedParamsOnlyChange) {
      return;
    }

    track(getPageViewUrl(nextUrl));
  };

  events.on('routeChangeComplete', handleRouteChange);

  return () => {
    events.off('routeChangeComplete', handleRouteChange);
  };
}
