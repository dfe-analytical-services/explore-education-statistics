import eesTenant from '@common/tenants/eesTenant';
import egsTenant from '@common/tenants/egsTenant';
import { Tenant, TenantKey } from '@common/tenants/types';

export const defaultTenantKey: TenantKey = 'ees';

export const tenants: Record<TenantKey, Tenant> = {
  ees: eesTenant,
  egs: egsTenant,
};

export function isTenantKey(value: unknown): value is TenantKey {
  return typeof value === 'string' && Object.hasOwn(tenants, value);
}

export function getTenant(key?: string): Tenant {
  if (!key) {
    return tenants[defaultTenantKey];
  }

  if (!isTenantKey(key)) {
    throw new Error(`Unknown tenant key: '${key}'`);
  }

  return tenants[key];
}

export { eesTenant, egsTenant };
export * from '@common/tenants/types';
