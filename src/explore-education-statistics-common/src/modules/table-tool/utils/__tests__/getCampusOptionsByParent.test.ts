import getCampusOptionsByParent, {
  getCampusParentKey,
  hasNestedCampuses,
} from '@common/modules/table-tool/utils/getCampusOptionsByParent';
import { SubjectMeta } from '@common/services/tableBuilderService';

describe('getCampusOptionsByParent', () => {
  test('keys campuses by the parent level, code and name', () => {
    const options: SubjectMeta['locations'] = {
      school: {
        legend: 'School',
        options: [
          { id: 'school-1', label: 'School 1', value: '100001' },
          { id: 'school-1-renamed', label: 'School 1 New', value: '100001' },
        ],
      },
      campus: {
        legend: 'Campus',
        options: [
          {
            label: 'School 1',
            level: 'school',
            value: '100001',
            options: [
              { id: 'campus-1', label: 'Main Site', value: 'M0000101' },
            ],
          },
          {
            label: 'School 1 New',
            level: 'school',
            value: '100001',
            options: [
              { id: 'campus-2', label: 'North Campus', value: 'C0000102' },
            ],
          },
        ],
      },
    };

    // A renamed school keeps its own campuses rather
    // than sharing them with its old name.
    expect(hasNestedCampuses(options)).toBe(true);
    expect(getCampusOptionsByParent(options)).toEqual({
      school: {
        '100001::School 1': [
          { id: 'campus-1', label: 'Main Site', value: 'M0000101' },
        ],
        '100001::School 1 New': [
          { id: 'campus-2', label: 'North Campus', value: 'C0000102' },
        ],
      },
    });
  });

  test('leaves out campuses whose parent level is not in the options', () => {
    const options: SubjectMeta['locations'] = {
      campus: {
        legend: 'Campus',
        options: [
          {
            label: 'Provider 1',
            level: 'provider',
            value: '10000001',
            options: [
              { id: 'campus-1', label: 'Main Site', value: 'M0000101' },
            ],
          },
        ],
      },
    };

    expect(getCampusOptionsByParent(options)).toEqual({});
    expect(hasNestedCampuses(options)).toBe(false);
  });
});

describe('hasNestedCampuses', () => {
  const school = { label: 'School 1', value: '100001', id: 'school-1' };
  const campus = {
    legend: 'Campus',
    options: [
      {
        label: school.label,
        value: school.value,
        level: 'school',
        options: [{ id: 'campus-1', label: 'Main Site', value: 'M1' }],
      },
    ],
  };

  test('keeps campuses separate when only another school has a total row', () => {
    expect(
      hasNestedCampuses({
        campus,
        school: {
          legend: 'School',
          options: [{ id: 'school-2', label: 'School 2', value: '100002' }],
        },
      }),
    ).toBe(false);
  });

  test('keeps campuses separate when two local authorities contain the same school', () => {
    expect(
      hasNestedCampuses({
        campus,
        school: {
          legend: 'School',
          options: [
            { label: 'LA 1', value: 'LA1', options: [school] },
            {
              label: 'LA 2',
              value: 'LA2',
              options: [{ ...school, id: 'school-1-moved' }],
            },
          ],
        },
      }),
    ).toBe(false);
  });
});

describe('getCampusParentKey', () => {
  test('ignores a code suffix added to a clashing label', () => {
    expect(
      getCampusParentKey({ label: 'School 1 (100001)', value: '100001' }),
    ).toBe(getCampusParentKey({ label: 'School 1', value: '100001' }));
  });

  test('keeps different names of the same code apart', () => {
    expect(getCampusParentKey({ label: 'School 1', value: '100001' })).not.toBe(
      getCampusParentKey({ label: 'School 1 New', value: '100001' }),
    );
  });
});
