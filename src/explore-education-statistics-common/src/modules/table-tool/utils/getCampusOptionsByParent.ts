import {
  LocationLeafOption,
  SubjectMeta,
} from '@common/services/tableBuilderService';
import { Dictionary } from '@common/types/util';

export const campusLevelKey = 'campus';

/**
 * Campus options are grouped by their parent location (a school, provider
 * or institution), where each group's value is the parent's code
 * (e.g. the URN or UKPRN).
 *
 * Returns the campus options keyed by the parent's level and then by the
 * parent's key (see {@link getCampusParentKey}), so campuses can be shown
 * with their parent location. Parent levels that aren't in the options
 * are left out.
 */
export default function getCampusOptionsByParent(
  options: SubjectMeta['locations'],
): Dictionary<Dictionary<LocationLeafOption[]>> {
  const campusLevel = options[campusLevelKey];

  if (!campusLevel) {
    return {};
  }

  return campusLevel.options.reduce<
    Dictionary<Dictionary<LocationLeafOption[]>>
  >((acc, group) => {
    if (!group.level || !group.options || !options[group.level]) {
      return acc;
    }

    const parentKey = getCampusParentKey(group);

    acc[group.level] ??= {};
    acc[group.level][parentKey] = [
      ...(acc[group.level][parentKey] ?? []),
      ...group.options,
    ];

    return acc;
  }, {});
}

/**
 * Identifies a campus's parent location by both its code and its name.
 *
 * A code alone isn't enough, as the same school can appear under more than
 * one name (e.g. if it's renamed between time periods) and each name is a
 * separate location with its own campuses.
 *
 * Labels that clash get their code appended (e.g. `School 1 (100001)`), and
 * this can differ between the parent and campus options, so it's ignored.
 */
export function getCampusParentKey({
  label,
  value,
}: {
  label: string;
  value: string;
}): string {
  const codeSuffix = ` (${value})`;
  const name = label.endsWith(codeSuffix)
    ? label.slice(0, -codeSuffix.length)
    : label;

  return `${value}::${name}`;
}

/**
 * Returns true if every campus option can be shown with its parent location.
 */
export function hasNestedCampuses(options: SubjectMeta['locations']): boolean {
  const campusLevel = options[campusLevelKey];

  if (!campusLevel?.options.length) {
    return false;
  }

  const parentCounts = new Map<string, Map<string, number>>();

  return campusLevel.options.every(group => {
    if (!group.level || !group.options || !options[group.level]) {
      return false;
    }

    let counts = parentCounts.get(group.level);
    if (!counts) {
      counts = options[group.level].options
        .flatMap(option => option.options ?? [option])
        .reduce((acc, parent) => {
          if (parent.id) {
            const key = getCampusParentKey(parent);
            acc.set(key, (acc.get(key) ?? 0) + 1);
          }
          return acc;
        }, new Map<string, number>());
      parentCounts.set(group.level, counts);
    }

    return counts.get(getCampusParentKey(group)) === 1;
  });
}
