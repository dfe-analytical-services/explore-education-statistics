import { LocationFilter } from '@common/modules/table-tool/types/filters';

/**
 * Create a label that identifies a {@param location} in the chart builder.
 *
 * Campus names aren't unique (e.g. every school can have an
 * 'Unassigned students' campus, and a campus can share its school's name),
 * so campuses include their parent and campus code.
 */
export default function getLocationLabel(location: LocationFilter): string {
  if (location.level !== 'campus') {
    return location.label;
  }

  const parent = location.group ? `${location.group}: ` : '';

  return `${parent}${location.label} (${location.code})`;
}
