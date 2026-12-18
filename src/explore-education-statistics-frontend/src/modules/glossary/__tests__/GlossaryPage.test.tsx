import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import GlossaryPage from '@frontend/modules/glossary/GlossaryPage';
import { screen } from '@testing-library/react';
import React from 'react';

describe('GlossaryPage', () => {
  test('describes the glossary using the EES subject by default', () => {
    render(<GlossaryPage categories={[]} />);

    expect(
      screen.getByText(
        'Browse our A to Z list of definitions for terms used across education statistics and data.',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByLabelText(
        'Search our A to Z list of definitions for terms used across education statistics and data.',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Education statistics: methodology' }),
    ).toHaveAttribute('href', '/methodology');
  });

  test('describes the glossary using the subject from a different tenant', () => {
    render(<GlossaryPage categories={[]} />, { tenant: testTenant });

    expect(
      screen.getByText(
        'Browse our A to Z list of definitions for terms used across testing statistics and data.',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByLabelText(
        'Search our A to Z list of definitions for terms used across testing statistics and data.',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Testing statistics: methodology' }),
    ).toHaveAttribute('href', '/methodology');
    expect(screen.queryByText(/education/i)).not.toBeInTheDocument();
  });
});
