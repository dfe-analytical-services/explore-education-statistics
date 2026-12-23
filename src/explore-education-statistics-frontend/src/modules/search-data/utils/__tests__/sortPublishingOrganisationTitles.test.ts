import sortPublishingOrganisationTitles from '../sortPublishingOrganisationTitles';

describe('sortPublishingOrganisationTitles', () => {
  test('returns an empty array when no organisations provided', () => {
    expect(sortPublishingOrganisationTitles([], 'Ofsted')).toEqual([]);
  });

  test('sorts organisations alphabetically when there is no lead organisation', () => {
    expect(
      sortPublishingOrganisationTitles([
        'Ofsted',
        'Skills England',
        'Department for Education',
        'Ofqual',
      ]),
    ).toEqual([
      'Department for Education',
      'Ofqual',
      'Ofsted',
      'Skills England',
    ]);
  });

  test('sorts the lead organisation first, then the rest alphabetically', () => {
    expect(
      sortPublishingOrganisationTitles(
        ['Ofsted', 'Skills England', 'Department for Education', 'Ofqual'],
        'Skills England',
      ),
    ).toEqual([
      'Skills England',
      'Department for Education',
      'Ofqual',
      'Ofsted',
    ]);
  });

  test('sorts alphabetically when the lead organisation is not in the list', () => {
    expect(
      sortPublishingOrganisationTitles(
        ['Ofsted', 'Ofqual', 'Skills England'],
        'Department for Education',
      ),
    ).toEqual(['Ofqual', 'Ofsted', 'Skills England']);
  });

  test('returns a single organisation unchanged', () => {
    expect(sortPublishingOrganisationTitles(['Ofsted'], 'Ofqual')).toEqual([
      'Ofsted',
    ]);
  });
});
