import { getTenant } from '@common/tenants';
import { Tenant } from '@common/tenants/types';
import getPublicEnv from '@frontend/utils/publicEnv';

/**
 * Returns the tenant (brand) for the current environment, chosen by the
 * `TENANT` env var. Returns the EES tenant if it is empty, and throws if it
 * is an unknown key.
 *
 * Use this outside React. Components should use `useTenant()` instead.
 */
export default function getCurrentTenant(): Tenant {
  return getTenant(getPublicEnv('TENANT'));
}
