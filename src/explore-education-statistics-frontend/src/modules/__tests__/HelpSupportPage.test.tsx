import render from '@common-test/render';
import testTenant, {
  fullTestTenant,
  minimalTestTenant,
} from '@common-test/testTenant';
import HelpSupportPage from '@frontend/pages/help-support';
import { screen, within } from '@testing-library/react';
import React from 'react';

describe('HelpSupportPage', () => {
  test('renders the EES organisation and standards guidance by default', () => {
    render(<HelpSupportPage />);

    expect(
      screen.getByRole('link', {
        name: 'the Department for Education (DfE) (opens in new tab)',
      }),
    ).toHaveAttribute(
      'href',
      'https://www.gov.uk/government/organisations/department-for-education',
    );

    expect(
      screen.getByText(/All the statistics and data published/),
    ).toHaveTextContent(
      "Code of Practice for Official Statistics (opens in new tab) and DfE's Standards for official statistics (opens in new tab).",
    );

    expect(
      screen.getByText(
        "The service contains all of DfE's published official statistics.",
      ),
    ).toBeInTheDocument();

    expect(
      screen.getByText(
        'The explore education statistics service is operated by the Department for Education (DfE).',
      ),
    ).toBeInTheDocument();
  });

  test('renders the organisation and standards guidance from a different tenant', () => {
    render(<HelpSupportPage />, { tenant: fullTestTenant });

    expect(
      screen.getByRole('link', {
        name: 'the Test Organisation (TO) (opens in new tab)',
      }),
    ).toHaveAttribute('href', 'https://test-organisation.example.com');

    expect(
      screen.getByText(/All the statistics and data published/),
    ).toHaveTextContent(
      "Code of Practice for Official Statistics (opens in new tab) and TO's Standards for official statistics (opens in new tab).",
    );
    expect(
      screen.getByRole('link', {
        name: 'Standards for official statistics (opens in new tab)',
      }),
    ).toHaveAttribute(
      'href',
      'https://test-organisation.example.com/standards',
    );

    expect(
      screen.getByText(
        'The test statistics service is operated by the Test Organisation (TO).',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'test.contact@example.com' }),
    ).toHaveAttribute('href', 'mailto:test.contact@example.com');

    expect(
      screen.getByText(/the range of testing-related statistics and data/),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Testing statistics: methodology' }),
    ).toHaveAttribute('href', '/methodology');
    expect(
      screen.getByText(/definitions and terms used across testing statistics/),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Testing statistics: glossary' }),
    ).toHaveAttribute('href', '/glossary');

    expect(
      screen.queryByText(/Department for Education/),
    ).not.toBeInTheDocument();
  });

  test('ends the Code of Practice sentence cleanly when the tenant has no standards URL', () => {
    render(<HelpSupportPage />, { tenant: testTenant });

    expect(
      screen.getByText(/All the statistics and data published/),
    ).toHaveTextContent(
      /Code of Practice for Official Statistics \(opens in new tab\)\.$/,
    );
    expect(
      screen.queryByRole('link', {
        name: 'Standards for official statistics (opens in new tab)',
      }),
    ).not.toBeInTheDocument();
  });

  test('uses the organisation name with its article when the tenant has no acronym', () => {
    render(<HelpSupportPage />, { tenant: minimalTestTenant });

    // Scoped, as the footer has a link with the same name.
    expect(
      within(screen.getByText(/has been built by/)).getByRole('link', {
        name: 'the Test Organisation (opens in new tab)',
      }),
    ).toHaveAttribute('href', 'https://test-organisation.example.com');
    expect(
      screen.getByText(
        "The service contains all of the Test Organisation's published official statistics.",
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByText(
        'The test statistics service is operated by the Test Organisation.',
      ),
    ).toBeInTheDocument();
  });

  test('hides the general enquiry section when the tenant has no public enquiries details', () => {
    render(<HelpSupportPage />, { tenant: minimalTestTenant });

    expect(
      screen.queryByRole('heading', { name: 'Have a general enquiry?' }),
    ).not.toBeInTheDocument();
    expect(screen.queryByText(/Phone:/)).not.toBeInTheDocument();
  });
});
