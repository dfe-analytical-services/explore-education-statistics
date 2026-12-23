import React from 'react';
import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import PublishingOrganisations from '@common/modules/find-statistics/components/PublishingOrganisations';
import {
  Organisation,
  OrganisationTitle,
} from '@common/services/types/organisation';
import { screen } from '@testing-library/react';

describe('PublishingOrganisations', () => {
  const createOrganisation = (title: OrganisationTitle): Organisation => ({
    id: title,
    title,
    url: `https://${title}.example.com`,
    useGISLogo: true,
    logoFileName: 'crest.png',
  });

  const organisations: Organisation[] = [
    createOrganisation('Ofsted'),
    createOrganisation('Skills England'),
    createOrganisation('Department for Education'),
    createOrganisation('Ofqual'),
  ];

  const getRenderedTitles = () =>
    screen
      .getAllByText(
        (_, element) =>
          element?.tagName === 'SPAN' &&
          organisations.some(org => org.title === element.textContent),
      )
      .map(element => element.textContent);

  test("lists the brand's lead organisation first, then the rest alphabetically", () => {
    render(
      <PublishingOrganisations publishingOrganisations={organisations} />,
      {
        tenant: { ...testTenant, leadPublishingOrganisationTitle: 'Ofqual' },
      },
    );

    expect(getRenderedTitles()).toEqual([
      'Ofqual',
      'Department for Education',
      'Ofsted',
      'Skills England',
    ]);
  });

  test('lists every organisation alphabetically when the brand has no lead organisation', () => {
    render(
      <PublishingOrganisations publishingOrganisations={organisations} />,
      {
        tenant: testTenant,
      },
    );

    expect(getRenderedTitles()).toEqual([
      'Department for Education',
      'Ofqual',
      'Ofsted',
      'Skills England',
    ]);
  });
});
