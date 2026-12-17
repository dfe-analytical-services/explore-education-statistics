import ContactUsPage from '@admin/pages/ContactUsPage';
import render from '@common-test/render';
import testTenant, { fullTestTenant } from '@common-test/testTenant';
import { screen } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';

describe('ContactUsPage', () => {
  test('uses the service name, subject and contact email from the tenant', () => {
    renderPage();

    expect(
      screen.getByRole('heading', { name: 'Contact test statistics' }),
    ).toBeInTheDocument();
    expect(
      screen.getByText(/questions about testing statistics and data contact:/),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'test.contact@example.com' }),
    ).toHaveAttribute('href', 'mailto:test.contact@example.com');
  });

  test('shows the statistical policy and FOI sections when the tenant has them', () => {
    renderPage(fullTestTenant);

    expect(
      screen.getByRole('heading', { name: 'Statistical policy enquiries' }),
    ).toBeInTheDocument();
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
        name: 'freedom of information (FOI) request',
      }),
    ).toHaveAttribute('href', 'https://test-organisation.example.com/foi');
  });

  test('hides the statistical policy and FOI sections when the tenant has neither', () => {
    renderPage(testTenant);

    expect(
      screen.queryByRole('heading', { name: 'Statistical policy enquiries' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('heading', {
        name: 'Freedom of information (FOI) requests',
      }),
    ).not.toBeInTheDocument();
  });

  function renderPage(tenant = testTenant) {
    return render(
      <MemoryRouter>
        <ContactUsPage />
      </MemoryRouter>,
      { tenant },
    );
  }
});
