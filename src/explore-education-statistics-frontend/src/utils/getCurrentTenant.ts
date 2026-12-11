import { getTenant, isTenantKey } from '@common/tenants';
import { Tenant } from '@common/tenants/types';
import getPublicEnv from '@frontend/utils/publicEnv';

/**
 * Returns the tenant (brand) for the current environment, chosen by the
 * `TENANT` env var. Returns the default (EES) tenant if it is empty or an
 * unknown key, so the site keeps working. `instrumentation.ts` reports an
 * unknown key when the server starts.
 *
 * Use this outside React. Components should use `useTenant()` instead.
 */
export default function getCurrentTenant(): Tenant {
  const key = getPublicEnv('TENANT');

  return getTenant(isTenantKey(key) ? key : undefined);
}
