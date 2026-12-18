import {
  ApiDataSetChangeItem,
  compareTimePeriodLabels,
  getFilterChanges,
  getIndicatorChanges,
  getLocationChanges,
  getRemovedGeographicLevels,
  getSectionChangeStatus,
  getTimePeriodChangeStatus,
  sortChangedItemsFirst,
} from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import {
  FiltersMapping,
  IndicatorsMapping,
  LocationsMapping,
} from '@admin/services/apiDataSetVersionService';

describe('getApiDataSetVersionChanges', () => {
  describe('getIndicatorChanges', () => {
    const testMapping: IndicatorsMapping = {
      candidates: {
        Indicator1: { label: 'Indicator 1' },
        Indicator2Updated: { label: 'Indicator 2 updated' },
        Indicator3: { label: 'Indicator 3 relabelled' },
        Indicator6: { label: 'Indicator 6' },
      },
      mappings: {
        Indicator1: {
          candidateKey: 'Indicator1',
          publicId: 'indicator-1',
          source: { label: 'Indicator 1' },
          type: 'AutoMapped',
        },
        Indicator2: {
          candidateKey: 'Indicator2Updated',
          publicId: 'indicator-2',
          source: { label: 'Indicator 2' },
          type: 'ManualMapped',
        },
        Indicator3: {
          candidateKey: 'Indicator3',
          publicId: 'indicator-3',
          source: { label: 'Indicator 3' },
          type: 'AutoMapped',
        },
        Indicator4: {
          publicId: 'indicator-4',
          source: { label: 'Indicator 4' },
          type: 'AutoNone',
        },
        Indicator5: {
          publicId: 'indicator-5',
          source: { label: 'Indicator 5' },
          type: 'ManualNone',
        },
      },
    };

    test('returns the change for each item', () => {
      const { items } = getIndicatorChanges(testMapping);

      expect(
        items.map(item => ({
          type: item.type,
          source: item.source?.label,
          candidate: item.candidate?.label,
        })),
      ).toEqual([
        {
          type: 'Mapped',
          source: 'Indicator 2',
          candidate: 'Indicator 2 updated',
        },
        { type: 'Unmapped', source: 'Indicator 4', candidate: undefined },
        { type: 'NoMapping', source: 'Indicator 5', candidate: undefined },
        { type: 'Unchanged', source: 'Indicator 1', candidate: 'Indicator 1' },
        // Auto mapped, but the label has changed.
        {
          type: 'Mapped',
          source: 'Indicator 3',
          candidate: 'Indicator 3 relabelled',
        },
        { type: 'New', source: undefined, candidate: 'Indicator 6' },
      ]);
    });

    test('returns Major status when items have been removed', () => {
      expect(getIndicatorChanges(testMapping).status).toBe('Major');
    });

    test('returns Major status when the backend reports a major change', () => {
      expect(
        getIndicatorChanges(
          {
            candidates: { Indicator1: { label: 'Indicator 1' } },
            mappings: {
              Indicator1: {
                candidateKey: 'Indicator1',
                publicId: 'indicator-1',
                source: { label: 'Indicator 1' },
                type: 'AutoMapped',
              },
            },
          },
          { hasMajorChange: true },
        ).status,
      ).toBe('Major');
    });

    test('returns Minor status when items are only new or mapped', () => {
      expect(
        getIndicatorChanges({
          candidates: {
            Indicator1: { label: 'Indicator 1' },
            Indicator2: { label: 'Indicator 2' },
          },
          mappings: {
            Indicator1: {
              candidateKey: 'Indicator1',
              publicId: 'indicator-1',
              source: { label: 'Indicator 1' },
              type: 'AutoMapped',
            },
          },
        }).status,
      ).toBe('Minor');
    });

    test('returns NoChange status when everything is auto mapped like-for-like', () => {
      expect(
        getIndicatorChanges({
          candidates: { Indicator1: { label: 'Indicator 1' } },
          mappings: {
            Indicator1: {
              candidateKey: 'Indicator1',
              publicId: 'indicator-1',
              source: { label: 'Indicator 1' },
              type: 'AutoMapped',
            },
          },
        }).status,
      ).toBe('NoChange');
    });
  });

  describe('getLocationChanges', () => {
    const testMapping: LocationsMapping = {
      levels: {
        localAuthority: {
          candidates: {
            Location1: { label: 'Location 1', code: 'code-1' },
            Location2Updated: { label: 'Location 2 updated', code: 'code-2b' },
            Location3: { label: 'Location 3 renamed', code: 'code-3' },
            Location5: { label: 'Location 5', code: 'code-5' },
          },
          mappings: {
            Location1: {
              candidateKey: 'Location1',
              publicId: 'location-1',
              source: { label: 'Location 1', code: 'code-1' },
              type: 'AutoMapped',
            },
            Location2: {
              candidateKey: 'Location2Updated',
              publicId: 'location-2',
              source: { label: 'Location 2', code: 'code-2' },
              type: 'ManualMapped',
            },
            Location3: {
              candidateKey: 'Location3',
              publicId: 'location-3',
              source: { label: 'Location 3', code: 'code-3' },
              type: 'AutoMapped',
            },
            Location4: {
              publicId: 'location-4',
              source: { label: 'Location 4', code: 'code-4' },
              type: 'ManualNone',
            },
          },
        },
        region: {
          candidates: {},
          mappings: {
            Region1: {
              publicId: 'region-1',
              source: { label: 'Region 1', code: 'region-code-1' },
              type: 'AutoNone',
            },
          },
        },
        country: {
          candidates: {
            England: { label: 'England', code: 'E92000001' },
          },
          mappings: {},
        },
      },
    };

    test('returns the change for each item, grouped by level', () => {
      const { items } = getLocationChanges(testMapping);

      expect(
        items.map(item => ({
          group: item.groupLabel,
          type: item.type,
          label: item.candidate?.label ?? item.source?.label,
        })),
      ).toEqual([
        {
          group: 'Local Authority',
          type: 'Mapped',
          label: 'Location 2 updated',
        },
        { group: 'Local Authority', type: 'NoMapping', label: 'Location 4' },
        { group: 'Local Authority', type: 'Unchanged', label: 'Location 1' },
        // Auto mapped on code, but the label has changed.
        {
          group: 'Local Authority',
          type: 'Mapped',
          label: 'Location 3 renamed',
        },
        { group: 'Local Authority', type: 'New', label: 'Location 5' },
        // Whole level deleted.
        { group: 'Region', type: 'NoMapping', label: 'Region 1' },
        // Whole level new.
        { group: 'Country', type: 'New', label: 'England' },
      ]);
    });

    test('returns Major status when locations have been removed', () => {
      expect(getLocationChanges(testMapping).status).toBe('Major');
    });
  });

  describe('getFilterChanges', () => {
    const testMapping: FiltersMapping = {
      candidates: {
        Filter1: {
          label: 'Filter 1',
          options: {
            Option1: { label: 'Option 1' },
            Option3: { label: 'Option 3' },
          },
        },
        Filter3: {
          label: 'Filter 3',
          options: {
            Option5: { label: 'Option 5' },
          },
        },
      },
      mappings: {
        Filter1: {
          candidateKey: 'Filter1',
          publicId: 'filter-1',
          source: { label: 'Filter 1' },
          type: 'AutoMapped',
          optionMappings: {
            Option1: {
              candidateKey: 'Option1',
              publicId: 'option-1',
              source: { label: 'Option 1' },
              type: 'AutoMapped',
            },
            Option2: {
              publicId: 'option-2',
              source: { label: 'Option 2' },
              type: 'AutoNone',
            },
          },
        },
        Filter2: {
          publicId: 'filter-2',
          source: { label: 'Filter 2' },
          type: 'AutoNone',
          optionMappings: {
            Option4: {
              publicId: 'option-4',
              source: { label: 'Option 4' },
              type: 'AutoNone',
            },
          },
        },
      },
    };

    test('returns the change for each option, grouped by filter', () => {
      const { items, status } = getFilterChanges(testMapping);

      expect(
        items.map(item => ({
          group: item.groupLabel,
          type: item.type,
          label: item.candidate?.label ?? item.source?.label,
        })),
      ).toEqual([
        { group: 'Filter 1', type: 'Unmapped', label: 'Option 2' },
        { group: 'Filter 1', type: 'Unchanged', label: 'Option 1' },
        { group: 'Filter 1', type: 'New', label: 'Option 3' },
        // Whole filter deleted.
        { group: 'Filter 2', type: 'NoMapping', label: 'Option 4' },
        // Whole filter new.
        { group: 'Filter 3', type: 'New', label: 'Option 5' },
      ]);
      expect(status).toBe('Major');
    });
  });

  describe('getSectionChangeStatus', () => {
    const item = (
      type: ApiDataSetChangeItem['type'],
    ): ApiDataSetChangeItem => ({
      key: type,
      type,
    });

    test('returns NoChange when there are no items', () => {
      expect(getSectionChangeStatus([])).toBe('NoChange');
    });

    test('returns Major when there is a major change but no items', () => {
      expect(getSectionChangeStatus([], true)).toBe('Major');
    });

    test.each([
      ['Unmapped', 'Major'],
      ['NoMapping', 'Major'],
      ['Mapped', 'Minor'],
      ['New', 'Minor'],
      ['Unchanged', 'NoChange'],
    ] as const)('returns correct status for %s item', (type, expected) => {
      expect(getSectionChangeStatus([item('Unchanged'), item(type)])).toBe(
        expected,
      );
    });
  });

  describe('sortChangedItemsFirst', () => {
    test('puts changed items first, keeping their order', () => {
      const items: ApiDataSetChangeItem[] = [
        { key: '1', type: 'Unchanged' },
        { key: '2', type: 'New' },
        { key: '3', type: 'Unchanged' },
        { key: '4', type: 'NoMapping' },
        { key: '5', type: 'Mapped' },
      ];

      expect(sortChangedItemsFirst(items).map(item => item.key)).toEqual([
        '2',
        '4',
        '5',
        '1',
        '3',
      ]);
    });
  });

  describe('getRemovedGeographicLevels', () => {
    test('returns live levels missing from the draft', () => {
      expect(
        getRemovedGeographicLevels(
          ['National', 'Regional', 'Local authority'],
          ['National', 'Local authority', 'School'],
        ),
      ).toEqual(['Regional']);
    });

    test('returns all live levels when the draft has none', () => {
      expect(getRemovedGeographicLevels(['National'])).toEqual(['National']);
    });
  });

  describe('compareTimePeriodLabels', () => {
    test.each([
      ['2018', '2019'],
      ['2018/19', '2019/20'],
      ['2024/25 Q1', '2024/25 Q2'],
      ['2020 Week 2', '2020 Week 10'],
      ['2021 February', '2021 October'],
      ['2021 December', '2022 January'],
    ])('%s is before %s', (a, b) => {
      expect(compareTimePeriodLabels(a, b)).toBeLessThan(0);
      expect(compareTimePeriodLabels(b, a)).toBeGreaterThan(0);
    });

    test('returns 0 for equal labels', () => {
      expect(compareTimePeriodLabels('2018/19', '2018/19')).toBe(0);
    });
  });

  describe('getTimePeriodChangeStatus', () => {
    const live = { start: '2018/19', end: '2022/23' };

    test('returns NoChange when the ranges are equal', () => {
      expect(getTimePeriodChangeStatus(live, { ...live })).toBe('NoChange');
    });

    test('returns Minor when the range has been extended', () => {
      expect(
        getTimePeriodChangeStatus(live, { start: '2017/18', end: '2023/24' }),
      ).toBe('Minor');
    });

    test('returns Major when the start has moved later', () => {
      expect(
        getTimePeriodChangeStatus(live, { start: '2019/20', end: '2023/24' }),
      ).toBe('Major');
    });

    test('returns Major when the end has moved earlier', () => {
      expect(
        getTimePeriodChangeStatus(live, { start: '2018/19', end: '2021/22' }),
      ).toBe('Major');
    });

    test('returns Major when the draft has no time periods', () => {
      expect(getTimePeriodChangeStatus(live)).toBe('Major');
    });
  });
});
