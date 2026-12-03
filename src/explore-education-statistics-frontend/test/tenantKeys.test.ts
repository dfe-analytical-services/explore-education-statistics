import { tenants } from '@common/tenants';
import tenantKeys from '../tenantKeys';

describe('tenantKeys', () => {
  test('matches the keys of the tenants lookup', () => {
    expect([...tenantKeys].sort()).toEqual(Object.keys(tenants).sort());
  });
});
