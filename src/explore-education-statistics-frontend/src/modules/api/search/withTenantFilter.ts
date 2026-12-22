import { defaultTenantKey } from '@common/tenants';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';

/**
 * Adds the current tenant's condition to a search filter, so that search only
 * returns the tenant's documents. Use it on the server for every query, as
 * filters sent by the browser can't be trusted.
 *
 * The default (EES) tenant also matches documents with no tenant, which were
 * indexed before the `tenant` field was added.
 */
export default function withTenantFilter(filter?: string): string {
  // The key is always one of the known tenant keys, so it's safe to put in
  // the filter without escaping.
  const { key } = getCurrentTenant();

  const condition =
    key === defaultTenantKey
      ? `(tenant eq '${key}' or tenant eq null)`
      : `tenant eq '${key}'`;

  return filter ? `(${filter}) and ${condition}` : condition;
}
