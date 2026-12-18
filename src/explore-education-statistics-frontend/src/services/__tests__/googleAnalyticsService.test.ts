import {
  initGoogleAnalytics,
  logPageView,
} from '@frontend/services/googleAnalyticsService';
import subscribeToPageViews from '@frontend/utils/subscribeToPageViews';
import Router from 'next/router';
import ReactGA from 'react-ga4';

jest.mock('react-ga4');
jest.unmock('next/router');

describe('googleAnalyticsService page views', () => {
  let unsubscribe: (() => void) | undefined;

  beforeAll(() => {
    initGoogleAnalytics('G-test');
  });

  afterEach(() => {
    unsubscribe?.();
    window.history.replaceState(null, '', '/');
  });

  test('overrides both the page path and location so GA does not use the saved search URL', () => {
    window.history.replaceState(
      null,
      '',
      '/data-tables/test-publication/search?prototype=true&searchId=first',
    );

    unsubscribe = subscribeToPageViews(Router.events, logPageView);

    expect(ReactGA.send).toHaveBeenCalledTimes(1);
    expect(ReactGA.send).toHaveBeenCalledWith({
      hitType: 'pageview',
      page: '/data-tables/test-publication/search?prototype=true',
      location:
        'http://localhost/data-tables/test-publication/search?prototype=true',
    });

    Router.events.emit(
      'routeChangeComplete',
      '/data-tables/test-publication/search?prototype=true',
      { shallow: true },
    );

    expect(ReactGA.send).toHaveBeenCalledTimes(1);
  });
});
