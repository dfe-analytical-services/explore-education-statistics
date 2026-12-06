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
 * parent's code, so campuses can be shown with their parent location.
 * Parent levels that aren't in the options are left out.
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

    acc[group.level] ??= {};
    acc[group.level][group.value] = [
      ...(acc[group.level][group.value] ?? []),
      ...group.options,
    ];

    return acc;
  }, {});
}

/**
 * Returns true if every campus option can be shown with its parent location.
 */
export function hasNestedCampuses(options: SubjectMeta['locations']): boolean {
  const campusLevel = options[campusLevelKey];

  return (
    !!campusLevel &&
    campusLevel.options.length > 0 &&
    campusLevel.options.every(
      group => !!group.level && !!group.options && !!options[group.level],
    )
  );
}
