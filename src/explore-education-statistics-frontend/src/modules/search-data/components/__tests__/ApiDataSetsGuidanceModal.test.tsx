import render from '@common-test/render';
import testTenant from '@common-test/testTenant';
import ApiDataSetsGuidanceModal from '@frontend/modules/search-data/components/ApiDataSetsGuidanceModal';
import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import React from 'react';

describe('ApiDataSetsGuidanceModal', () => {
  test('describes all data sets using the EES subject by default', async () => {
    render(<ApiDataSetsGuidanceModal />);

    await userEvent.click(
      screen.getByRole('button', { name: 'What are API data sets?' }),
    );

    expect(
      await screen.findByText(
        /Select this option to browse the complete library of education statistics\./,
      ),
    ).toBeInTheDocument();
  });

  test('describes all data sets using the subject from a different tenant', async () => {
    render(<ApiDataSetsGuidanceModal />, { tenant: testTenant });

    await userEvent.click(
      screen.getByRole('button', { name: 'What are API data sets?' }),
    );

    expect(
      await screen.findByText(
        /Select this option to browse the complete library of testing statistics\./,
      ),
    ).toBeInTheDocument();
  });
});
