import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import AccessibilityStatementPage from '@frontend/pages/accessibility-statement';
import { screen } from '@testing-library/react';
import React from 'react';

describe('AccessibilityStatementPage', () => {
  test("names the EES website's address by default", () => {
    render(<AccessibilityStatementPage />);

    expect(
      screen.getByText(/This accessibility statement applies to the/),
    ).toHaveTextContent(
      'This accessibility statement applies to the explore-education-statistics.service.gov.uk website.',
    );
  });

  test("names the website's address from a different tenant", () => {
    render(<AccessibilityStatementPage />, { tenant: testTenant });

    expect(
      screen.getByText(/This accessibility statement applies to the/),
    ).toHaveTextContent(
      'This accessibility statement applies to the test-statistics-service.example.com website.',
    );
  });
});
