import getApiDataSetFilterMappings from '@admin/pages/release/data/utils/getApiDataSetFilterMappings';
import getApiDataSetIndicatorMappings from '@admin/pages/release/data/utils/getApiDataSetIndicatorMappings';
import getApiDataSetLocationMappings from '@admin/pages/release/data/utils/getApiDataSetLocationMappings';
import { TimePeriodRange } from '@admin/services/apiDataSetService';
import {
  FiltersMapping,
  IndicatorsMapping,
  LocationOptionSource,
  LocationsMapping,
  MappingType,
} from '@admin/services/apiDataSetVersionService';
import getLocationCodeEntries from '@common/utils/getLocationCodeEntries';
import locationLevelsMap, {
  LocationLevelKey,
} from '@common/utils/locationLevelsMap';
import camelCase from 'lodash/camelCase';

/**
 * The overall change for a category (time periods, locations, filters or
 * indicators) between the live version and the draft version.
 *
 * Follows the same rules as API data set versioning:
 * - Major: something in the live version no longer exists in the draft version
 * - Minor: items have been added or mapped to differently labelled items
 * - NoChange: everything has been auto mapped like-for-like
 */
export type ApiDataSetChangeStatus = 'Major' | 'Minor' | 'NoChange';

/**
 * - Unmapped: live item that still needs mapping (AutoNone)
 * - NoMapping: live item with no equivalent in the draft version (ManualNone,
 *   or a deleted location level / filter that can't be mapped)
 * - Mapped: live item mapped to a draft item that has changed
 * - New: draft item that no live item has been mapped to
 * - Unchanged: live item auto mapped like-for-like to a draft item
 */
export type ApiDataSetItemChangeType =
  'Unmapped' | 'NoMapping' | 'Mapped' | 'New' | 'Unchanged';

export interface ApiDataSetChangeItem {
  key: string;
  type: ApiDataSetItemChangeType;
  groupKey?: string;
  groupLabel?: string;
  /**
   * The item in the live version. Not set for new items.
   */
  source?: LocationOptionSource;
  /**
   * The item in the draft version. Not set for unmapped items or items
   * with no mapping.
   */
  candidate?: LocationOptionSource;
}

export interface ApiDataSetSectionChanges {
  items: ApiDataSetChangeItem[];
  status: ApiDataSetChangeStatus;
}

export const removedChangeTypes: ApiDataSetItemChangeType[] = [
  'Unmapped',
  'NoMapping',
];

export function isChangedItem(item: ApiDataSetChangeItem): boolean {
  return item.type !== 'Unchanged';
}

export function getSectionChangeStatus(
  items: ApiDataSetChangeItem[],
  hasMajorChange = false,
): ApiDataSetChangeStatus {
  if (
    hasMajorChange ||
    items.some(item => removedChangeTypes.includes(item.type))
  ) {
    return 'Major';
  }

  if (items.some(isChangedItem)) {
    return 'Minor';
  }

  return 'NoChange';
}

/**
 * Sorts items so that changed items come before unchanged
 * items, otherwise keeping their original order.
 */
export function sortChangedItemsFirst<T extends ApiDataSetChangeItem>(
  items: T[],
): T[] {
  return [
    ...items.filter(item => isChangedItem(item)),
    ...items.filter(item => !isChangedItem(item)),
  ];
}

function getMappedOrUnchangedType(
  mappingType: MappingType,
  source: LocationOptionSource,
  candidate: LocationOptionSource,
): ApiDataSetItemChangeType {
  if (mappingType === 'ManualMapped') {
    return 'Mapped';
  }

  return isSameItem(source, candidate) ? 'Unchanged' : 'Mapped';
}

function getNoneType(mappingType: MappingType): ApiDataSetItemChangeType {
  return mappingType === 'AutoNone' ? 'Unmapped' : 'NoMapping';
}

function isSameItem(
  source: LocationOptionSource,
  candidate: LocationOptionSource,
): boolean {
  if (source.label !== candidate.label) {
    return false;
  }

  const sourceCodes = getLocationCodeEntries(source);
  const candidateCodes = getLocationCodeEntries(candidate);

  return (
    sourceCodes.length === candidateCodes.length &&
    sourceCodes.every(
      (code, index) =>
        code.key === candidateCodes[index].key &&
        code.value === candidateCodes[index].value,
    )
  );
}

export function getLocationChanges(
  locationsMapping: LocationsMapping,
  { hasMajorChange = false }: { hasMajorChange?: boolean } = {},
): ApiDataSetSectionChanges {
  const {
    autoMappedLocations,
    mappableLocations,
    newLocations,
    newLocationGroups,
    deletedLocationGroups,
  } = getApiDataSetLocationMappings(locationsMapping);

  // Same level keys as `getApiDataSetLocationMappings`.
  const levels = Object.keys(locationsMapping.levels).map(
    level => camelCase(level) as LocationLevelKey,
  );

  const items: ApiDataSetChangeItem[] = [];

  levels.forEach(level => {
    const group = {
      groupKey: level,
      groupLabel: locationLevelsMap[level]?.label ?? level,
    };

    deletedLocationGroups[level]?.forEach((source, index) => {
      items.push({
        ...group,
        key: `${level}-deleted-${index}`,
        type: 'NoMapping',
        source,
      });
    });

    mappableLocations[level]?.forEach(({ mapping, candidate }) => {
      items.push({
        ...group,
        key: `${level}-${mapping.sourceKey}`,
        type: candidate
          ? getMappedOrUnchangedType(mapping.type, mapping.source, candidate)
          : getNoneType(mapping.type),
        source: mapping.source,
        candidate,
      });
    });

    autoMappedLocations[level]?.forEach(({ mapping, candidate }) => {
      items.push({
        ...group,
        key: `${level}-${mapping.sourceKey}`,
        type: getMappedOrUnchangedType(mapping.type, mapping.source, candidate),
        source: mapping.source,
        candidate,
      });
    });

    newLocations[level]?.forEach(candidate => {
      items.push({
        ...group,
        key: `${level}-new-${candidate.key}`,
        type: 'New',
        candidate,
      });
    });

    newLocationGroups[level]?.forEach((candidate, index) => {
      items.push({
        ...group,
        key: `${level}-new-group-${index}`,
        type: 'New',
        candidate,
      });
    });
  });

  return {
    items,
    status: getSectionChangeStatus(items, hasMajorChange),
  };
}

export function getFilterChanges(
  filtersMapping: FiltersMapping,
  { hasMajorChange = false }: { hasMajorChange?: boolean } = {},
): ApiDataSetSectionChanges {
  const {
    autoMappedFilterOptions,
    mappableFilterOptions,
    newFilterOptions,
    mappableFilters,
    newFilters,
  } = getApiDataSetFilterMappings(filtersMapping);

  const items: ApiDataSetChangeItem[] = [];

  const getGroupLabel = (filterKey: string) =>
    filtersMapping.mappings[filterKey]?.source.label ??
    filtersMapping.candidates[filterKey]?.label ??
    filterKey;

  const filterKeys = [
    ...Object.keys(filtersMapping.mappings),
    ...Object.keys(newFilters),
  ];

  filterKeys.forEach(filterKey => {
    const group = { groupKey: filterKey, groupLabel: getGroupLabel(filterKey) };

    // Whole filter has no mapping, so all its options are removed.
    const unmappedFilter = mappableFilters[filterKey];

    if (unmappedFilter) {
      Object.entries(unmappedFilter.optionMappings).forEach(
        ([optionKey, optionMapping]) => {
          items.push({
            ...group,
            key: `${filterKey}-${optionKey}`,
            type: 'NoMapping',
            source: optionMapping.source,
          });
        },
      );
    }

    mappableFilterOptions[filterKey]?.forEach(({ mapping, candidate }) => {
      items.push({
        ...group,
        key: `${filterKey}-${mapping.sourceKey}`,
        type: candidate
          ? getMappedOrUnchangedType(mapping.type, mapping.source, candidate)
          : getNoneType(mapping.type),
        source: mapping.source,
        candidate,
      });
    });

    autoMappedFilterOptions[filterKey]?.forEach(({ mapping, candidate }) => {
      items.push({
        ...group,
        key: `${filterKey}-${mapping.sourceKey}`,
        type: getMappedOrUnchangedType(mapping.type, mapping.source, candidate),
        source: mapping.source,
        candidate,
      });
    });

    newFilterOptions[filterKey]?.forEach(candidate => {
      items.push({
        ...group,
        key: `${filterKey}-new-${candidate.key}`,
        type: 'New',
        candidate,
      });
    });

    // Whole filter is new, so all its options are new.
    const newFilter = newFilters[filterKey];

    if (newFilter) {
      Object.entries(newFilter.options).forEach(([optionKey, candidate]) => {
        items.push({
          ...group,
          key: `${filterKey}-new-${optionKey}`,
          type: 'New',
          candidate,
        });
      });
    }
  });

  return {
    items,
    status: getSectionChangeStatus(items, hasMajorChange),
  };
}

export function getIndicatorChanges(
  indicatorsMapping: IndicatorsMapping,
  { hasMajorChange = false }: { hasMajorChange?: boolean } = {},
): ApiDataSetSectionChanges {
  const { autoMappedIndicators, mappableIndicators, newIndicators } =
    getApiDataSetIndicatorMappings(indicatorsMapping);

  const items: ApiDataSetChangeItem[] = [
    ...mappableIndicators.map(({ mapping, candidate }) => ({
      key: mapping.sourceKey,
      type: candidate
        ? getMappedOrUnchangedType(mapping.type, mapping.source, candidate)
        : getNoneType(mapping.type),
      source: mapping.source,
      candidate,
    })),
    ...autoMappedIndicators.map(({ mapping, candidate }) => ({
      key: mapping.sourceKey,
      type: getMappedOrUnchangedType(mapping.type, mapping.source, candidate),
      source: mapping.source,
      candidate,
    })),
    ...newIndicators.map(candidate => ({
      key: `new-${candidate.key}`,
      type: 'New' as const,
      candidate,
    })),
  ];

  return {
    items,
    status: getSectionChangeStatus(items, hasMajorChange),
  };
}

/**
 * Any live geographic levels that aren't in the draft version.
 */
export function getRemovedGeographicLevels(
  liveLevels: string[],
  draftLevels: string[] = [],
): string[] {
  return liveLevels.filter(level => !draftLevels.includes(level));
}

const months = [
  'january',
  'february',
  'march',
  'april',
  'may',
  'june',
  'july',
  'august',
  'september',
  'october',
  'november',
  'december',
];

/**
 * Compares two formatted time period labels (e.g. '2018/19', '2024/25 Q1',
 * '2020 Week 10', '2021 March') of the same type.
 */
export function compareTimePeriodLabels(a: string, b: string): number {
  const parse = (label: string): number[] => {
    const year = Number(label.match(/\d{4}/)?.[0] ?? 0);
    const rest = label
      .replace(/^\d{4}(\/\d{2,4})?/, '')
      .trim()
      .toLowerCase();

    const monthIndex = months.findIndex(month => rest.includes(month));
    const numbers = (rest.match(/\d+/g) ?? []).map(Number);

    return [year, monthIndex, ...numbers];
  };

  const aParts = parse(a);
  const bParts = parse(b);

  for (let i = 0; i < Math.max(aParts.length, bParts.length); i += 1) {
    const diff = (aParts[i] ?? -1) - (bParts[i] ?? -1);

    if (diff !== 0) {
      return diff;
    }
  }

  return a.localeCompare(b);
}

/**
 * Only the start and end of each range are available, so a time
 * period removed from the middle of the range can't be detected.
 */
export function getTimePeriodChangeStatus(
  live: TimePeriodRange,
  draft?: TimePeriodRange,
): ApiDataSetChangeStatus {
  if (!draft) {
    return 'Major';
  }

  if (live.start === draft.start && live.end === draft.end) {
    return 'NoChange';
  }

  if (
    compareTimePeriodLabels(draft.start, live.start) > 0 ||
    compareTimePeriodLabels(draft.end, live.end) < 0
  ) {
    return 'Major';
  }

  return 'Minor';
}
