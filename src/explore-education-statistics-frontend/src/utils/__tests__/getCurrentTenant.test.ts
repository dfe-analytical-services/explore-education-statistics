import eesTenant from '@common/tenants/eesTenant';
import egsTenant from '@common/tenants/egsTenant';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';

describe('getCurrentTenant', () => {
  const originalEnv = process.env;

  beforeEach(() => {
    process.env = { ...originalEnv };
  });

  afterEach(() => {
    process.env = originalEnv;
  });

  test('returns the tenant for the TENANT key', () => {
    process.env.TENANT = 'egs';

    expect(getCurrentTenant()).toBe(egsTenant);
  });

  test('returns the EES tenant when TENANT is `ees`', () => {
    process.env.TENANT = 'ees';

    expect(getCurrentTenant()).toBe(eesTenant);
  });

  test('returns the EES tenant when TENANT is empty', () => {
    process.env.TENANT = '';

    expect(getCurrentTenant()).toBe(eesTenant);
  });

  test('returns the EES tenant when TENANT is not set', () => {
    delete process.env.TENANT;

    expect(getCurrentTenant()).toBe(eesTenant);
  });

  test('returns the EES tenant when TENANT is an unknown key', () => {
    process.env.TENANT = 'not-a-tenant';

    expect(getCurrentTenant()).toBe(eesTenant);
  });
});
