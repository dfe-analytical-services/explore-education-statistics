import subscribeToPageViews from '@frontend/utils/subscribeToPageViews';
import Router from 'next/router';

jest.unmock('next/router');

describe('subscribeToPageViews', () => {
  const searchPath = '/data-tables/test-publication/search';
  const trackPageView = jest.fn();
  let unsubscribe: (() => void) | undefined;

  beforeEach(() => {
    window.history.replaceState(null, '', searchPath);
  });

  afterEach(() => {
    unsubscribe?.();
    window.history.replaceState(null, '', '/');
  });

  test('tracks an initial saved search without its ID, preserving other parameters and the fragment', () => {
    window.history.replaceState(
      null,
      '',
      `${searchPath}?prototype=true&searchId=first#searchResults`,
    );

    unsubscribe = subscribeToPageViews(Router.events, trackPageView);

    expect(trackPageView.mock.calls).toEqual([
      [`${searchPath}?prototype=true#searchResults`],
    ]);
  });

  test('does not track shallow additions, removals or replacements of a search ID', () => {
    unsubscribe = subscribeToPageViews(Router.events, trackPageView);

    [
      `${searchPath}?searchId=first`,
      searchPath,
      `${searchPath}?searchId=second`,
      `${searchPath}?searchId=third`,
    ].forEach(uri => {
      Router.events.emit('routeChangeComplete', uri, { shallow: true });
    });

    expect(trackPageView.mock.calls).toEqual([[searchPath]]);
  });

  test('removes untracked parameters on any page', () => {
    unsubscribe = subscribeToPageViews(Router.events, trackPageView);

    const otherSearchPath = '/data-tables/other-publication/search';

    [
      `${otherSearchPath}?searchId=first`,
      '/data-catalogue?themeId=theme-1&searchId=first',
    ].forEach(uri => {
      Router.events.emit('routeChangeComplete', uri, { shallow: true });
    });

    expect(trackPageView.mock.calls).toEqual([
      [searchPath],
      [otherSearchPath],
      ['/data-catalogue?themeId=theme-1'],
    ]);
  });

  test('tracks unrelated shallow filter changes without changing their parameters or encoding', () => {
    window.history.replaceState(
      null,
      '',
      '/find-statistics?search=pupil%20absence',
    );
    unsubscribe = subscribeToPageViews(Router.events, trackPageView);

    Router.events.emit(
      'routeChangeComplete',
      '/find-statistics?search=pupil%20absence&sortBy=newest',
      { shallow: true },
    );

    expect(trackPageView.mock.calls).toEqual([
      ['/find-statistics?search=pupil%20absence'],
      ['/find-statistics?search=pupil%20absence&sortBy=newest'],
    ]);
  });

  test('unsubscribes so remounting does not duplicate page views', () => {
    unsubscribe = subscribeToPageViews(Router.events, trackPageView);
    unsubscribe();
    unsubscribe = subscribeToPageViews(Router.events, trackPageView);
    trackPageView.mockClear();

    Router.events.emit('routeChangeComplete', '/data-tables', {
      shallow: false,
    });

    expect(trackPageView.mock.calls).toEqual([['/data-tables']]);
  });
});
