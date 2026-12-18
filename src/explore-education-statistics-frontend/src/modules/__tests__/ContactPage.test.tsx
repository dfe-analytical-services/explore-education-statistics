import render from '@common-test/render';
import testTenant, {
  fullTestTenant,
  minimalTestTenant,
} from '@common-test/testTenant';
import ContactPage from '@frontend/pages/contact-us';
import { screen } from '@testing-library/react';
import React from 'react';

describe('ContactPage', () => {
  test('renders the EES contact details by default', () => {
    render(<ContactPage />);

    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Contact explore education statistics',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('link', { name: 'explore.statistics@education.gov.uk' }),
    ).toHaveAttribute('href', 'mailto:explore.statistics@education.gov.uk');

    expect(
      screen.getByText(
        'Have a general question about education or the Department for Education?',
      ),
    ).toBeInTheDocument();
    expect(screen.getByText(/Phone: 0370 000 2288/)).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Statistical policy enquiries' }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('heading', {
        name: 'DfE Head of Profession for Statistics',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'freedom of information (FOI) request (opens in new tab)',
      }),
    ).toBeInTheDocument();
  });

  test('renders the contact details from a different tenant', () => {
    render(<ContactPage />, { tenant: fullTestTenant });

    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Contact test statistics',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('link', { name: 'test.contact@example.com' }),
    ).toHaveAttribute('href', 'mailto:test.contact@example.com');

    expect(
      screen.getByText('Have a general question about testing?'),
    ).toBeInTheDocument();
    expect(
      screen.getByText('Call the test enquiries line:'),
    ).toBeInTheDocument();
    expect(screen.getByText(/Phone: 01234 567890/)).toBeInTheDocument();

    expect(
      screen.getByRole('heading', {
        name: 'Test Head of Profession for Statistics',
      }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'test.hop@example.com' }),
    ).toHaveAttribute('href', 'mailto:test.hop@example.com');

    expect(
      screen.getByRole('link', {
        name: 'freedom of information (FOI) request (opens in new tab)',
      }),
    ).toHaveAttribute('href', 'https://test-organisation.example.com/foi');

    expect(
      screen.queryByText(/Department for Education/),
    ).not.toBeInTheDocument();
  });

  test('hides the statistical policy section when the tenant has no head of profession', () => {
    render(<ContactPage />, { tenant: testTenant });

    expect(
      screen.queryByRole('heading', { name: 'Statistical policy enquiries' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByText(/If you have a question about statistical policies/),
    ).not.toBeInTheDocument();
  });

  test('hides the FOI section when the tenant has no FOI URL', () => {
    render(<ContactPage />, { tenant: testTenant });

    expect(
      screen.queryByRole('heading', {
        name: 'Freedom of information (FOI) requests',
      }),
    ).not.toBeInTheDocument();
  });

  test('hides the general enquiry section when the tenant has no public enquiries details', () => {
    render(<ContactPage />, { tenant: minimalTestTenant });

    expect(
      screen.queryByRole('heading', { name: 'Have a general enquiry?' }),
    ).not.toBeInTheDocument();
    expect(screen.queryByText(/Phone:/)).not.toBeInTheDocument();
  });
});
