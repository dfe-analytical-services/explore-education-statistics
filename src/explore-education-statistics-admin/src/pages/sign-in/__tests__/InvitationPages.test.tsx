import ExpiredInvitePage from '@admin/pages/sign-in/ExpiredInvitePage';
import NoInvitationPage from '@admin/pages/sign-in/NoInvitationPage';
import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import { screen } from '@testing-library/react';
import React, { ReactNode } from 'react';
import { MemoryRouter } from 'react-router';

describe.each<[string, ReactNode]>([
  ['NoInvitationPage', <NoInvitationPage key="no-invitation" />],
  ['ExpiredInvitePage', <ExpiredInvitePage key="expired-invite" />],
])('%s', (_, page) => {
  test('uses the service name and contact email from the tenant', () => {
    render(<MemoryRouter>{page}</MemoryRouter>, { tenant: testTenant });

    expect(screen.getByTestId('page-title-caption')).toHaveTextContent(
      'Test statistics',
    );
    expect(screen.getByText(/You can request access to the/)).toHaveTextContent(
      'You can request access to the test statistics service by contacting test.contact@example.com.',
    );
    expect(
      screen.getByRole('link', { name: 'test.contact@example.com' }),
    ).toHaveAttribute('href', 'mailto:test.contact@example.com');
  });
});
