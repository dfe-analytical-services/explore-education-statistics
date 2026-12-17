// Import order is important - these should be at the top
import '@frontend/polyfill';
import '@frontend/loadEnv';
import '../styles/_all.scss';
import {
  ApplicationInsightsContextProvider as BaseApplicationInsightsContextProvider,
  useApplicationInsights,
} from '@common/contexts/ApplicationInsightsContext';
import { NetworkActivityContextProvider } from '@common/contexts/NetworkActivityContext';
import { TenantContextProvider } from '@common/contexts/TenantContext';
import composeProviders from '@common/hocs/composeProviders';
import useMounted from '@common/hooks/useMounted';
import { Dictionary } from '@common/types';
import { useCookies } from '@frontend/hooks/useCookies';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';
import getPublicEnv from '@frontend/utils/publicEnv';
import subscribeToPageViews from '@frontend/utils/subscribeToPageViews';
import NextApp, { AppContext, AppProps } from 'next/app';
import Head from 'next/head';
import { useRouter } from 'next/router';
import React, { ReactNode, useEffect, useState } from 'react';
import {
  DehydratedState,
  HydrationBoundary,
  QueryClient,
  QueryClientProvider as BaseQueryClientProvider,
} from '@tanstack/react-query';
import { parseCookies } from 'nookies';

const ApplicationInsightsTracking = () => {
  const appInsights = useApplicationInsights();
  const router = useRouter();

  useEffect(() => {
    if (!appInsights) {
      return undefined;
    }

    return subscribeToPageViews(router.events, uri => {
      appInsights.trackPageView({ uri });
    });
  }, [appInsights, router.events]);

  return null;
};

type Props = AppProps<{ dehydratedState?: DehydratedState }> & {
  cookies: Dictionary<string>;
};

export default function App({ Component, pageProps, cookies }: Props) {
  const router = useRouter();
  const { getCookie } = useCookies(cookies);

  useMounted(() => {
    let isMounted = true;
    let unsubscribe: (() => void) | undefined;

    if (getPublicEnv('GA_TRACKING_ID') && getCookie('disableGA') !== 'true') {
      import('@frontend/services/googleAnalyticsService').then(
        ({ initGoogleAnalytics, logPageView }) => {
          if (!isMounted) {
            return;
          }

          initGoogleAnalytics(getPublicEnv('GA_TRACKING_ID'));
          unsubscribe = subscribeToPageViews(router.events, logPageView);
        },
      );
    }

    document.body.classList.add('govuk-frontend-supported');

    return () => {
      isMounted = false;
      unsubscribe?.();
    };
  });

  return (
    <Providers>
      <Head>
        <meta name="viewport" content="width=device-width, initial-scale=1" />
      </Head>

      <ApplicationInsightsTracking />

      <HydrationBoundary state={pageProps.dehydratedState}>
        <Component {...pageProps} />
      </HydrationBoundary>
    </Providers>
  );
}

App.getInitialProps = async (appContext: AppContext) => {
  const appProps = await NextApp.getInitialProps(appContext);

  return {
    ...appProps,
    cookies: parseCookies(appContext.ctx),
  };
};

const Providers = composeProviders(
  TenantProvider,
  ApplicationInsightsContextProvider,
  NetworkActivityContextProvider,
  QueryClientProvider,
);

function TenantProvider({ children }: { children?: ReactNode }) {
  return (
    <TenantContextProvider tenant={getCurrentTenant()}>
      {children}
    </TenantContextProvider>
  );
}

function ApplicationInsightsContextProvider({
  children,
}: {
  children?: ReactNode;
}) {
  return (
    <BaseApplicationInsightsContextProvider
      instrumentationKey={getPublicEnv('APPINSIGHTS_INSTRUMENTATIONKEY')}
    >
      {children}
    </BaseApplicationInsightsContextProvider>
  );
}

function QueryClientProvider({ children }: { children?: ReactNode }) {
  const [queryClient] = useState(() => new QueryClient());

  return (
    <BaseQueryClientProvider client={queryClient}>
      {children}
    </BaseQueryClientProvider>
  );
}
