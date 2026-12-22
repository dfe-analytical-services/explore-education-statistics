import render from '@common-test/render';
import testTenant, {
  fullTestTenant,
  minimalTestTenant,
} from '@common-test/testTenant';
import { PublicationListSummary } from '@common/services/publicationService';
import HomePageRedesign from '@frontend/modules/home/HomePageRedesign';
import { screen, within } from '@testing-library/react';
import React from 'react';

jest.mock('@azure/search-documents', () => ({
  SearchClient: jest.fn(),
  AzureKeyCredential: jest.fn(),
  odata: jest.fn(),
}));

jest.mock('@frontend/services/azurePublicationService');
jest.mock('@frontend/services/azureDataSetService');

describe('HomePageRedesign', () => {
  const testLatestReleases: PublicationListSummary[] = [
    {
      id: 'release-1',
      published: '2026-11-20T09:30:00Z',
      rank: 1,
      slug: 'publication-1',
      latestReleaseSlug: '2025-26',
      summary: 'Publication 1 summary',
      theme: 'Theme 1',
      title: 'Publication 1',
      type: 'OfficialStatistics',
    },
    {
      id: 'release-2',
      published: '2026-11-19T09:30:00Z',
      rank: 2,
      slug: 'publication-2',
      latestReleaseSlug: '2024-25',
      theme: 'Theme 2',
      title: 'Publication 2',
      type: 'AccreditedOfficialStatistics',
    },
  ];

  test('renders the latest releases', () => {
    render(<HomePageRedesign latestReleases={testLatestReleases} />);

    const latestReleases = within(
      screen.getByRole('list', { name: 'Latest releases' }),
    ).getAllByRole('listitem');
    expect(latestReleases).toHaveLength(2);

    expect(
      within(latestReleases[0]).getByRole('link', { name: 'Publication 1' }),
    ).toHaveAttribute('href', '/find-statistics/publication-1/2025-26');
    expect(
      within(latestReleases[0]).getByText('Publication 1 summary'),
    ).toBeInTheDocument();
    expect(within(latestReleases[0]).getByText('Theme 1')).toBeInTheDocument();

    expect(
      within(latestReleases[1]).getByRole('link', { name: 'Publication 2' }),
    ).toHaveAttribute('href', '/find-statistics/publication-2/2024-25');
    expect(within(latestReleases[1]).getByText('Theme 2')).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'Explore all of our statistical releases',
      }),
    ).toBeInTheDocument();
  });

  test('renders a message when there are no latest releases', () => {
    render(<HomePageRedesign latestReleases={[]} />);

    expect(screen.getByText('No releases found.')).toBeInTheDocument();
    expect(
      screen.queryByRole('list', { name: 'Latest releases' }),
    ).not.toBeInTheDocument();
  });

  test('renders a message when the latest releases could not be loaded', () => {
    render(<HomePageRedesign latestReleases={null} />);

    expect(
      screen.getByText('Could not load the latest releases.'),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('list', { name: 'Latest releases' }),
    ).not.toBeInTheDocument();
  });

  test('renders the EES related services and general enquiry section by default', () => {
    render(<HomePageRedesign latestReleases={[]} />);

    const relatedServices = screen.getByRole('heading', {
      name: 'Related services',
      level: 2,
    });
    expect(relatedServices).toHaveAttribute('id', 'related-services');
    expect(
      screen.getByRole('link', {
        name: 'Statistics at DfE (opens in new tab)',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Have a general enquiry?' }),
    ).toBeInTheDocument();

    expect(
      screen.getByText(
        'Have a general question about education or the Department for Education?',
      ),
    ).toBeInTheDocument();
  });

  test('renders the related services and public enquiries from the tenant', () => {
    render(<HomePageRedesign latestReleases={[]} />, {
      tenant: fullTestTenant,
    });

    expect(
      screen.getByRole('heading', { name: 'Related services', level: 2 }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', {
        name: 'Test Related Service (opens in new tab)',
      }),
    ).toHaveAttribute('href', 'https://related-service.example.com');
    expect(
      screen.queryByRole('link', {
        name: 'Statistics at DfE (opens in new tab)',
      }),
    ).not.toBeInTheDocument();

    expect(
      screen.getByText('Have a general question about testing?'),
    ).toBeInTheDocument();
    expect(
      screen.getByText(
        'The test statistics service is operated by the Test Organisation (TO).',
      ),
    ).toBeInTheDocument();
  });

  test('hides the related services section for a tenant with no relatedServices', () => {
    render(<HomePageRedesign latestReleases={[]} />, { tenant: testTenant });

    expect(
      screen.queryByRole('heading', { name: 'Related services', level: 2 }),
    ).not.toBeInTheDocument();
    expect(
      within(
        screen.getByRole('navigation', { name: 'On this page' }),
      ).queryByRole('link', { name: 'Related services' }),
    ).not.toBeInTheDocument();
  });

  test('hides the related services section for a tenant with an empty relatedServices list', () => {
    render(<HomePageRedesign latestReleases={[]} />, {
      tenant: { ...fullTestTenant, relatedServices: [] },
    });

    expect(
      screen.queryByRole('heading', { name: 'Related services', level: 2 }),
    ).not.toBeInTheDocument();
    expect(
      within(
        screen.getByRole('navigation', { name: 'On this page' }),
      ).queryByRole('link', { name: 'Related services' }),
    ).not.toBeInTheDocument();
  });

  test('hides the general enquiry section and acronym for a tenant without them', () => {
    render(<HomePageRedesign latestReleases={[]} />, {
      tenant: minimalTestTenant,
    });

    expect(
      screen.queryByRole('heading', { name: 'Have a general enquiry?' }),
    ).not.toBeInTheDocument();
    expect(
      screen.getByText(
        'The test statistics service is operated by the Test Organisation.',
      ),
    ).toBeInTheDocument();
  });

  test('links to the related services section from the page navigation', () => {
    render(<HomePageRedesign latestReleases={[]} />);

    const nav = within(
      screen.getByRole('navigation', { name: 'On this page' }),
    );
    expect(nav.getByRole('link', { name: 'Related services' })).toHaveAttribute(
      'href',
      '#related-services',
    );
  });
});
