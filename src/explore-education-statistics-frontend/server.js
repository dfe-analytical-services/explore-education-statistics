const next = require('next');
const path = require('path');
const { loadEnvConfig } = require('@next/env');
const appInsights = require('applicationinsights');
const express = require('express');
const basicAuth = require('express-basic-auth');
const helmet = require('helmet');

const seoRedirects = require('./redirects');
const tenantKeys = require('./tenantKeys');

loadEnvConfig(__dirname);

// Check that the configured tenant is one that we support.
if (process.env.TENANT && !tenantKeys.includes(process.env.TENANT)) {
  throw new Error(
    `Unknown TENANT '${process.env.TENANT}'. Expected one of: ${tenantKeys.join(', ')}`,
  );
}

if (process.env.APPINSIGHTS_INSTRUMENTATIONKEY) {
  appInsights
    .setup(process.env.APPINSIGHTS_INSTRUMENTATIONKEY)
    .setAutoDependencyCorrelation(true)
    .setAutoCollectRequests(true)
    .setAutoCollectPerformance(true)
    .setAutoCollectExceptions(true)
    .setAutoCollectDependencies(true)
    .setAutoCollectConsole(true)
    .setUseDiskRetryCaching(true)
    .setSendLiveMetrics(true)
    .start();
}

const cspConnectSrc = [
  "'self'",
  `${process.env.CONTENT_API_BASE_URL}/`,
  `${process.env.DATA_API_BASE_URL}/`,
  `${process.env.NOTIFICATION_API_BASE_URL}/`,
  `${process.env.PUBLIC_API_BASE_URL}/`,
  `${process.env.AZURE_SEARCH_ENDPOINT}`,
  'https://*.googletagmanager.com',
  'https://*.google-analytics.com',
  'https://*.analytics.google.com',
  'https://dc.services.visualstudio.com/v2/track',

  // To allow a {PUBLIC_URL}/api requests when browsing the public site
  // from azurewebsites.net or azurefd.net (app service or front door urls),
  // which we may want to do for testing/debugging.
  // The regex ensures this URL is correct regardless of whether PUBLIC_URL ends with a slash
  `${process.env.PUBLIC_URL.replace(/\/$/, '')}/api/`,
];

const cspScriptSrc = [
  "'self'",
  'https://*.googletagmanager.com',
  'https://*.google-analytics.com/',
  'https://*.analytics.google.com',
  "'unsafe-inline'",
  "'unsafe-eval'",
];

const port = process.env.PORT || 3000;
const dev = process.env.NODE_ENV !== 'production';
const url = new URL(process.env.PUBLIC_URL);

const app = next({
  dev,
  hostname: url.hostname,
  port,
  // Next 16 defaults to Turbopack, but we still rely on our custom
  // webpack config in next.config.js.
  webpack: true,
});
const handleRequest = app.getRequestHandler();

async function startServer() {
  try {
    await app.prepare();
  } catch (e) {
    console.error(e);
    process.exit(1);
  }

  const server = express();

  server.head('/health', (req, res) => {
    return res.sendStatus(200);
  });

  server.get('/health', (req, res) => {
    res.set('Cache-Control', 'public, max-age=0, s-maxage=30');
    // deployedAt lets the deploy pipeline confirm that the instance answering health checks
    // is a newly-deployed one rather than a pre-existing one still shutting down - see
    // wait-for-app-service-restart.yml and DEPLOYED_AT in public-site-appsettings.bicep.
    return res
      .status(200)
      .json({ status: 'OK', deployedAt: process.env.DEPLOYED_AT });
  });

  function replaceLastOccurrence(input, pattern, replacement) {
    if (!input || !input.endsWith(pattern)) {
      return input;
    }

    return `${input.slice(0, -pattern.length)}${replacement}`;
  }

  /**
   * @returns An absolute URL if redirection is required; undefined otherwise.
   */
  function getRedirectUrl(request) {
    let redirectPath = request.path.toLowerCase();

    // Redirect URLs with trailing slash to equivalent without slash with 301
    redirectPath = replaceLastOccurrence(redirectPath, '/', '');

    // Bots are adding /1000 and Google isn't yet omitting them from its index automatically,
    // so we should redirect away from them
    redirectPath = replaceLastOccurrence(redirectPath, '/1000', '');

    // Search wrongly indexed pages from Google Search Console for matches
    // Redirect away if found to (eventually) clear routes from index
    redirectPath = seoRedirects[redirectPath] ?? redirectPath;

    const redirectionRequired =
      request.hostname.startsWith('www') ||
      redirectPath !== request.path.toLowerCase();

    if (redirectionRequired) {
      // Restore any search parameters on original request
      const requestUrl = new URL(request.url, url);
      const redirectUrl = new URL(`${redirectPath}${requestUrl.search}`, url);

      return redirectUrl.href;
    }

    return undefined;
  }

  server.use((req, res, nextFunc) => {
    // Return early for speed if redirect definitely isn't required
    if (
      (req.path === '/' && !req.hostname.startsWith('www')) ||
      req.url.startsWith('/assets') ||
      req.url.startsWith('/_next')
    ) {
      nextFunc();
      return undefined;
    }

    const redirectUrl = getRedirectUrl(req);
    if (redirectUrl) {
      return res.redirect(301, redirectUrl);
    }

    nextFunc();
    return undefined;
  });

  server.use(
    helmet({
      contentSecurityPolicy: {
        // Helmet 5+ merges its own default directives into ours unless this
        // is disabled. Keep the policy to exactly what is defined below.
        useDefaults: false,
        directives: {
          defaultSrc: ["'self'"],
          scriptSrc: cspScriptSrc,
          styleSrc: ["'self'", "'unsafe-inline'"],
          imgSrc: [
            "'self'",
            process.env.CONTENT_API_BASE_URL.replace('/api', ''),
            'data:',
            'https://*.googletagmanager.com',
            'https://*.google-analytics.com/',
            'https://*.analytics.google.com',
          ],
          fontSrc: ["'self'"],
          connectSrc:
            process.env.NODE_ENV !== 'production' ? ['*'] : cspConnectSrc,
          frameSrc: [
            "'self'",
            'https://department-for-education.shinyapps.io/',
            'https://dfe-analytical-services.github.io/',
          ],
          frameAncestors: ["'self'"],
          childSrc: ["'self'"],
        },
      },
      referrerPolicy: { policy: 'no-referrer-when-downgrade' },
    }),
  );

  if (process.env.BASIC_AUTH === 'true') {
    server.use(
      '/_next/static',
      express.static(path.resolve(__dirname, 'src/.next/static')),
    );

    const conditionalBasicAuth = (req, res, nextFunc) => {
      // No basic auth with public site specific /api/ endpoints, so accessing via azurewebsites.net or azurefd.net works
      if (req.path.startsWith('/api/')) {
        return nextFunc();
      }

      const auth = basicAuth({
        users: {
          [process.env.BASIC_AUTH_USERNAME]: process.env.BASIC_AUTH_PASSWORD,
        },
        challenge: true,
      });
      return auth(req, res, nextFunc);
    };
    server.use(conditionalBasicAuth);
  }

  // Express 5 requires named wildcards. The braces make the wildcard
  // optional, so this also matches the root path (/).
  server.get('/{*splat}', (req, res) => handleRequest(req, res));
  server.post('/{*splat}', (req, res) => handleRequest(req, res));

  server.listen(port, err => {
    if (err) {
      throw err;
    }
    console.log(`Server started on http://localhost:${port}`);
  });
}

startServer().catch(e => {
  appInsights.defaultClient?.trackException({ exception: e });

  console.error(e);
  process.exit(1);
});
