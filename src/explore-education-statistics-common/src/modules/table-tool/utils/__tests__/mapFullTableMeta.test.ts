import { LocationFilter } from '@common/modules/table-tool/types/filters';
import mapFullTableMeta from '@common/modules/table-tool/utils/mapFullTableMeta';
import { TableDataSubjectMeta } from '@common/services/tableBuilderService';

describe('mapFullTableMeta', () => {
  const testSubjectMeta: TableDataSubjectMeta = {
    publicationName: 'Test publication',
    subjectName: 'Test subject',
    dataSetFileId: 'data-set-file-id',
    boundaryLevels: [],
    timePeriodRange: [],
    filters: {},
    geoJsonAvailable: false,
    indicators: [],
    footnotes: [],
    isCroppedTable: false,
    locations: {},
  };

  test('groups campus locations under their parent school', () => {
    const result = mapFullTableMeta({
      ...testSubjectMeta,
      locations: {
        school: [
          { id: 'school-id-1', label: 'School 1', value: '000001' },
          { id: 'school-id-2', label: 'School 2', value: '000002' },
        ],
        campus: [
          {
            label: 'School 1',
            level: 'school',
            value: '000001',
            options: [
              { id: 'campus-id-1', label: 'Main Site', value: 'M0000101' },
              {
                id: 'campus-id-2',
                label: 'Unassigned students',
                value: 'S0000100',
              },
            ],
          },
          {
            label: 'School 2',
            level: 'school',
            value: '000002',
            options: [
              {
                id: 'campus-id-3',
                label: 'Unassigned students',
                value: 'S0000200',
              },
            ],
          },
        ],
      },
    });

    expect(result.locations).toEqual<LocationFilter[]>([
      new LocationFilter({
        id: 'school-id-1',
        label: 'School 1',
        value: '000001',
        level: 'school',
        group: 'School 1',
      }),
      new LocationFilter({
        id: 'school-id-2',
        label: 'School 2',
        value: '000002',
        level: 'school',
        group: 'School 2',
      }),
      new LocationFilter({
        id: 'campus-id-1',
        label: 'Main Site',
        value: 'M0000101',
        level: 'campus',
        group: 'School 1',
      }),
      new LocationFilter({
        id: 'campus-id-2',
        label: 'Unassigned students',
        value: 'S0000100',
        level: 'campus',
        group: 'School 1',
      }),
      new LocationFilter({
        id: 'campus-id-3',
        label: 'Unassigned students',
        value: 'S0000200',
        level: 'campus',
        group: 'School 2',
      }),
    ]);
  });
});
