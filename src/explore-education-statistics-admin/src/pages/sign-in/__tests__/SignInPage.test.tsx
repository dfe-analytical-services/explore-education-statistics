import SignInPage from '@admin/pages/sign-in/SignInPage';
import render from '@common-test/render';
import testTenant, { minimalTestTenant } from '@common-test/testTenant';
import { screen, within } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';

describe('SignInPage', () => {
  test('uses the service name from the tenant', () => {
    renderPage();

    expect(screen.getByTestId('page-title-caption')).toHaveTextContent(
      'Test statistics',
    );
    expect(
      within(screen.getByRole('banner')).getByRole('link', {
        name: 'Test statistics',
      }),
    ).toBeInTheDocument();
  });

  test('uses the organisation name and acronym from the tenant', () => {
    renderPage();

    expect(
      screen.getByText(
        'Use this service to create and publish Test Organisation (TO) official and accredited official statistics.',
      ),
    ).toBeInTheDocument();
  });

  test('leaves out the acronym when the tenant has none', () => {
    renderPage(minimalTestTenant);

    expect(
      screen.getByText(
        'Use this service to create and publish Test Organisation official and accredited official statistics.',
      ),
    ).toBeInTheDocument();
  });

  test('links to the organisation from the footer', () => {
    renderPage();

    const footer = within(screen.getByRole('contentinfo'));

    expect(footer.getByText(/This service is maintained by/)).toHaveTextContent(
      'This service is maintained by the Test Organisation',
    );
    expect(
      footer.getByRole('link', { name: 'the Test Organisation' }),
    ).toHaveAttribute('href', 'https://test-organisation.example.com');
  });

  function renderPage(tenant = testTenant) {
    return render(
      <MemoryRouter>
        <SignInPage />
      </MemoryRouter>,
      { tenant },
    );
  }
});
