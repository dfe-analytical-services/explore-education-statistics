/**
 * The count followed by the singular or plural wording, e.g. "1 data block" or
 * "3 data blocks".
 */
export default function formatCount(
  count: number,
  singular: string,
  plural: string,
): string {
  return `${count} ${count === 1 ? singular : plural}`;
}
