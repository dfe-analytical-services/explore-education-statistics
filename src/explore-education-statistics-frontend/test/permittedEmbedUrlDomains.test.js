const {
  defaultPermittedEmbedUrlDomains,
  getPermittedEmbedUrlDomains,
} = require('../permittedEmbedUrlDomains');

describe('getPermittedEmbedUrlDomains', () => {
  test('returns the default domains when not set', () => {
    expect(getPermittedEmbedUrlDomains(undefined)).toEqual(
      defaultPermittedEmbedUrlDomains,
    );
  });

  test.each(['none', ' None ', ''])('returns no domains for "%s"', value => {
    expect(getPermittedEmbedUrlDomains(value)).toEqual([]);
  });

  test('returns the trimmed domains from a comma-separated list', () => {
    expect(
      getPermittedEmbedUrlDomains(
        'https://dashboards.example.com/, https://apps.example.com,,',
      ),
    ).toEqual(['https://dashboards.example.com', 'https://apps.example.com']);
  });
});
