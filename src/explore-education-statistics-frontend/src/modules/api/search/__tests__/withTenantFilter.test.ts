import testTenant from '@common-test/testTenant';
import { Tenant } from '@common/tenants';
import withTenantFilter from '@frontend/modules/api/search/withTenantFilter';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';

jest.mock('@frontend/utils/getCurrentTenant');

const getCurrentTenantMock = jest.mocked(getCurrentTenant);

const egsTenant: Tenant = { ...testTenant, key: 'egs' };

describe('withTenantFilter', () => {
  describe('EES tenant', () => {
    beforeEach(() => {
      getCurrentTenantMock.mockReturnValue(testTenant);
    });

    test('matches EES documents and documents without a tenant', () => {
      expect(withTenantFilter()).toBe("(tenant eq 'ees' or tenant eq null)");
    });

    test('adds the condition to an existing filter', () => {
      expect(withTenantFilter("releaseType eq 'AdHocStatistics'")).toBe(
        "(releaseType eq 'AdHocStatistics') and (tenant eq 'ees' or tenant eq null)",
      );
    });

    test('treats an empty filter as no filter', () => {
      expect(withTenantFilter('')).toBe("(tenant eq 'ees' or tenant eq null)");
    });
  });

  describe('another tenant', () => {
    beforeEach(() => {
      getCurrentTenantMock.mockReturnValue(egsTenant);
    });

    test('only matches the tenant, not documents without a tenant', () => {
      expect(withTenantFilter()).toBe("tenant eq 'egs'");
    });

    test('adds the condition to an existing filter', () => {
      expect(
        withTenantFilter("releaseType eq 'AdHocStatistics' or themeId eq 'x'"),
      ).toBe(
        "(releaseType eq 'AdHocStatistics' or themeId eq 'x') and tenant eq 'egs'",
      );
    });
  });
});
