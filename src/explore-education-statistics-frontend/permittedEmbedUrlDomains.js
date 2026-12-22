/**
 * The domains EES embeds from, used when PERMITTED_EMBED_URL_DOMAINS isn't set.
 */
const defaultPermittedEmbedUrlDomains = [
  'https://department-for-education.shinyapps.io',
  'https://dfe-analytical-services.github.io',
];

/**
 * Gets the domains that release content can embed URLs from, for the CSP's
 * frame-src. Admin only lets URLs from the same domains be embedded.
 *
 * @param {string | undefined} value - comma-separated domains, or "none" to
 * turn embedding off. Not set means the EES domains. Set by the release
 * pipeline's "permittedEmbedUrlDomains" variable.
 * @returns {string[]} the domains, without trailing slashes
 */
function getPermittedEmbedUrlDomains(value) {
  if (value === undefined) {
    return defaultPermittedEmbedUrlDomains;
  }

  if (value.trim().toLowerCase() === 'none') {
    return [];
  }

  return value
    .split(',')
    .map(domain => domain.trim().replace(/\/+$/, ''))
    .filter(Boolean);
}

module.exports = {
  defaultPermittedEmbedUrlDomains,
  getPermittedEmbedUrlDomains,
};
