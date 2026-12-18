import getLocationLabel from '@admin/pages/release/datablocks/components/chart/utils/getLocationLabel';
import { LocationFilter } from '@common/modules/table-tool/types/filters';

describe('getLocationLabel', () => {
  test('returns the label for non-campus locations', () => {
    expect(
      getLocationLabel(
        new LocationFilter({
          id: 'barnet',
          label: 'Barnet',
          value: 'E09000003',
          level: 'localAuthority',
          group: 'Outer London',
        }),
      ),
    ).toBe('Barnet');
  });

  test('includes the parent and campus code for campuses', () => {
    expect(
      getLocationLabel(
        new LocationFilter({
          id: 'campus-1',
          label: 'Unassigned students',
          value: 'S0000100',
          level: 'campus',
          group: 'Test College One',
        }),
      ),
    ).toBe('Test College One: Unassigned students (S0000100)');
  });

  test('distinguishes a campus that shares its parent name', () => {
    expect(
      getLocationLabel(
        new LocationFilter({
          id: 'campus-2',
          label: 'Test College Three',
          value: 'M0471801',
          level: 'campus',
          group: 'Test College Three',
        }),
      ),
    ).toBe('Test College Three: Test College Three (M0471801)');
  });

  test('includes the campus code when there is no parent', () => {
    expect(
      getLocationLabel(
        new LocationFilter({
          id: 'campus-3',
          label: 'Main Site',
          value: 'M0000101',
          level: 'campus',
        }),
      ),
    ).toBe('Main Site (M0000101)');
  });
});
