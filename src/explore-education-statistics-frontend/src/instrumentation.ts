import { defaultTenantKey, isTenantKey } from '@common/tenants';

/**
 * Next.js calls this once when the server starts.
 */
// Next.js requires the named `register` export.
// eslint-disable-next-line import/prefer-default-export
export function register() {
  if (process.env.NEXT_RUNTIME !== 'nodejs') {
    return;
  }

  const { TENANT } = process.env;

  // Report an unknown brand key once, rather than failing every page.
  // `getCurrentTenant()` falls back to the default brand.
  if (TENANT && !isTenantKey(TENANT)) {
    // An `Error` logged with `console.error` is sent to App Insights as an
    // exception, as `server.js` turns on console collection.
    // eslint-disable-next-line no-console
    console.error(
      new Error(
        `Unknown TENANT '${TENANT}'. Using the '${defaultTenantKey}' brand instead.`,
      ),
    );
  }
}
