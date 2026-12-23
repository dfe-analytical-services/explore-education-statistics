/**
 * Sorts publishing organisation titles alphabetically, after the brand's lead
 * organisation (`leadPublishingOrganisationTitle`), if it has one.
 */
export default function sortPublishingOrganisationTitles(
  publishingOrganisations: string[],
  leadPublishingOrganisationTitle?: string,
): string[] {
  return [...publishingOrganisations].sort((a, b) => {
    if (a === leadPublishingOrganisationTitle) return -1;
    if (b === leadPublishingOrganisationTitle) return 1;

    // Sort remaining alphabetically
    return a.localeCompare(b);
  });
}
