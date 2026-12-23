import eesTenant from '@common/tenants/eesTenant';
import egsTenant from '@common/tenants/egsTenant';
import { getTenant, isTenantKey, tenants } from '@common/tenants/index';
import { Tenant } from '@common/tenants/types';

/**
 * Every top-level field a tenant may have. Tenants are bundled into the public
 * site, so all of these are sent to the browser. Admin-only fields must never
 * be added here or to the common `Tenant` type.
 */
const publicTenantFields: (keyof Tenant)[] = [
  'key',
  'service',
  'organisation',
  'contactEmail',
  'statisticsOverviewPageTitle',
  'relatedServices',
  'userResearchBanner',
  'pressOffice',
  'headOfProfession',
  'freedomOfInformationUrl',
  'officialStatisticsStandardsUrl',
  'leadPublishingOrganisationTitle',
];

describe('tenants', () => {
  describe('isTenantKey', () => {
    test('returns true for a known tenant key', () => {
      expect(isTenantKey('ees')).toBe(true);
      expect(isTenantKey('egs')).toBe(true);
    });

    test('returns false for an unknown tenant key', () => {
      expect(isTenantKey('not-a-tenant')).toBe(false);
    });

    test('returns false for non-string values', () => {
      expect(isTenantKey(undefined)).toBe(false);
      expect(isTenantKey(null)).toBe(false);
      expect(isTenantKey(123)).toBe(false);
    });
  });

  describe('getTenant', () => {
    test('returns the EES tenant when no key is given', () => {
      expect(getTenant()).toBe(eesTenant);
    });

    test('returns the EES tenant for an empty key', () => {
      expect(getTenant('')).toBe(eesTenant);
    });

    test('returns the EES tenant for the `ees` key', () => {
      expect(getTenant('ees')).toBe(eesTenant);
    });

    test('returns the EGS tenant for the `egs` key', () => {
      expect(getTenant('egs')).toBe(egsTenant);
    });

    test('throws for an unknown key', () => {
      expect(() => getTenant('not-a-tenant')).toThrow(
        "Unknown tenant key: 'not-a-tenant'",
      );
    });
  });

  describe('each tenant', () => {
    test.each(Object.entries(tenants))(
      'the `%s` tenant only has public fields',
      (_, tenant) => {
        expect(publicTenantFields).toEqual(
          expect.arrayContaining(Object.keys(tenant)),
        );
      },
    );

    test.each(Object.entries(tenants))(
      'the `%s` tenant is stored under its own key',
      (key, tenant) => {
        expect(tenant.key).toBe(key);
      },
    );
  });
});
