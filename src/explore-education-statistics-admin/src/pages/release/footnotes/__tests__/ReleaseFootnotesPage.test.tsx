import { testRelease } from '@admin/pages/release/__data__/testRelease';
import { ReleaseVersionContextProvider } from '@admin/pages/release/contexts/ReleaseVersionContext';
import ReleaseFootnotesPage from '@admin/pages/release/footnotes/ReleaseFootnotesPage';
import { releaseFootnotesRoute } from '@admin/routes/releaseRoutes';
import _footnoteService, {
  Footnote,
  FootnoteMeta,
} from '@admin/services/footnoteService';
import _permissionService from '@admin/services/permissionService';
import render from '@common-test/render';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import React from 'react';
import { generatePath } from 'react-router';
import TestRouterRenderer from '@admin/components/testing/TestRouterRenderer';

jest.mock('@admin/services/footnoteService');
const footnoteService = _footnoteService as jest.Mocked<
  typeof _footnoteService
>;

jest.mock('@admin/services/permissionService');
const permissionService = _permissionService as jest.Mocked<
  typeof _permissionService
>;

describe('ReleaseFootnotesPage', () => {
  const testFootnoteMeta: FootnoteMeta = {
    subjects: {
      'test-subject-1': {
        subjectId: 'test-subject-1',
        subjectName: 'Test subject 1',
        indicators: {},
        filters: {},
      },
    },
  };

  const testFootnotes: Footnote[] = [
    { id: 'footnote-1', content: 'Footnote 1 content', subjects: {} },
    { id: 'footnote-2', content: 'Footnote 2 content', subjects: {} },
    { id: 'footnote-3', content: 'Footnote 3 content', subjects: {} },
  ];

  describe('with footnotes', () => {
    test('renders the page with footnotes', async () => {
      permissionService.canUpdateRelease.mockResolvedValue(true);
      footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
      footnoteService.getFootnotes.mockResolvedValue(testFootnotes);
      renderPage();

      await waitFor(() => {
        expect(screen.getByText('Footnotes')).toBeInTheDocument();
      });

      expect(
        screen.getByRole('link', { name: 'Create footnote' }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('button', { name: 'Reorder footnotes' }),
      ).toBeInTheDocument();

      const footnote1 = within(
        screen.getByTestId('Footnote - Footnote 1 content'),
      );
      expect(footnote1.getByText('Footnote 1 content')).toBeInTheDocument();
      expect(
        footnote1.getByRole('link', { name: 'Edit footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote1.getByRole('button', { name: 'Delete footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote1.getByRole('button', {
          name: 'See matching criteria',
        }),
      ).toBeInTheDocument();

      const footnote2 = within(
        screen.getByTestId('Footnote - Footnote 2 content'),
      );
      expect(footnote2.getByText('Footnote 2 content')).toBeInTheDocument();
      expect(
        footnote2.getByRole('link', { name: 'Edit footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote2.getByRole('button', { name: 'Delete footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote2.getByRole('button', {
          name: 'See matching criteria',
        }),
      ).toBeInTheDocument();

      const footnote3 = within(
        screen.getByTestId('Footnote - Footnote 3 content'),
      );
      expect(footnote3.getByText('Footnote 3 content')).toBeInTheDocument();
      expect(
        footnote3.getByRole('link', { name: 'Edit footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote3.getByRole('button', { name: 'Delete footnote' }),
      ).toBeInTheDocument();
      expect(
        footnote3.getByRole('button', {
          name: 'See matching criteria',
        }),
      ).toBeInTheDocument();
    });

    test('shows the reordering UI when the reorder button is clicked', async () => {
      permissionService.canUpdateRelease.mockResolvedValue(true);
      footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
      footnoteService.getFootnotes.mockResolvedValue(testFootnotes);
      renderPage();

      await waitFor(() => {
        expect(screen.getByText('Footnotes')).toBeInTheDocument();
      });

      expect(
        screen.queryByRole('button', { name: 'Confirm order' }),
      ).not.toBeInTheDocument();
      expect(
        screen.getByRole('link', { name: 'Create footnote' }),
      ).toBeInTheDocument();

      await userEvent.click(
        screen.getByRole('button', { name: 'Reorder footnotes' }),
      );

      expect(
        screen.getByRole('button', { name: 'Confirm order' }),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('button', { name: 'Reorder footnotes' }),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('link', { name: 'Create footnote' }),
      ).not.toBeInTheDocument();

      expect(
        screen.queryByRole('link', { name: 'Edit footnote' }),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('button', { name: 'Delete footnote' }),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('button', { name: 'See matching criteria' }),
      ).not.toBeInTheDocument();

      const reorderableItems = screen.getAllByTestId('reorderable-item');

      expect(reorderableItems[0]).toBe(
        screen.getByRole('button', { name: 'Footnote 1 content' }),
      );
      expect(reorderableItems[1]).toBe(
        screen.getByRole('button', { name: 'Footnote 2 content' }),
      );
      expect(reorderableItems[2]).toBe(
        screen.getByRole('button', { name: 'Footnote 3 content' }),
      );
    });

    test('calls the footnotes service when confirm order is clicked', async () => {
      permissionService.canUpdateRelease.mockResolvedValue(true);
      footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
      footnoteService.getFootnotes.mockResolvedValue(testFootnotes);
      renderPage();

      await waitFor(() => {
        expect(screen.getByText('Footnotes')).toBeInTheDocument();
      });

      await userEvent.click(
        screen.getByRole('button', { name: 'Reorder footnotes' }),
      );
      await waitFor(() => {
        expect(screen.getByText('Confirm order')).toBeInTheDocument();
      });
      await userEvent.click(
        screen.getByRole('button', { name: 'Confirm order' }),
      );

      expect(footnoteService.updateFootnotesOrder).toHaveBeenCalledWith(
        'release-1',
        ['footnote-1', 'footnote-2', 'footnote-3'],
      );
    });
  });

  describe('rollover status', () => {
    test('shows each footnote’s status, and only a link to its data files when they are pending', async () => {
      permissionService.canUpdateRelease.mockResolvedValue(true);
      footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
      footnoteService.getFootnotes.mockResolvedValue([
        {
          ...testFootnotes[0],
          rolloverStatus: {
            status: 'DataFilePending',
            pendingDataFileIds: ['file-1', 'file-2'],
          },
        },
        {
          ...testFootnotes[1],
          rolloverStatus: {
            status: 'ValidationRequired',
            pendingDataFileIds: [],
          },
        },
        testFootnotes[2],
      ]);
      renderPage();

      const pendingFootnote = await screen.findByTestId(
        'Footnote - Footnote 1 content',
      );
      expect(
        within(pendingFootnote).getByText('Data file pending'),
      ).toBeInTheDocument();
      expect(
        within(pendingFootnote).getByRole('link', {
          name: 'Validate data file',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data?highlightDataFile=file-1,file-2#data-uploads',
      );
      expect(
        within(pendingFootnote).queryByRole('link', { name: 'Edit footnote' }),
      ).not.toBeInTheDocument();
      expect(
        within(pendingFootnote).queryByRole('button', {
          name: 'Delete footnote',
        }),
      ).not.toBeInTheDocument();
      expect(pendingFootnote).not.toHaveClass('validationRequired');

      const validationRequiredFootnote = screen.getByTestId(
        'Footnote - Footnote 2 content',
      );
      expect(
        within(validationRequiredFootnote).getByText('Validation required'),
      ).toBeInTheDocument();
      expect(
        within(validationRequiredFootnote).getByRole('link', {
          name: 'Edit footnote',
        }),
      ).toBeInTheDocument();
      expect(
        within(validationRequiredFootnote).getByRole('button', {
          name: 'Delete footnote',
        }),
      ).toBeInTheDocument();
      expect(validationRequiredFootnote).toHaveClass('validationRequired');

      const notRolledOverFootnote = screen.getByTestId(
        'Footnote - Footnote 3 content',
      );
      expect(
        within(notRolledOverFootnote).queryByText('Data file pending'),
      ).not.toBeInTheDocument();
      expect(
        within(notRolledOverFootnote).queryByText('Validation required'),
      ).not.toBeInTheDocument();
      expect(notRolledOverFootnote).not.toHaveClass('validationRequired');
    });

    test('does not add the status layout when no footnote has a status', async () => {
      permissionService.canUpdateRelease.mockResolvedValue(true);
      footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
      footnoteService.getFootnotes.mockResolvedValue(testFootnotes);
      renderPage();

      const footnote = await screen.findByTestId(
        'Footnote - Footnote 1 content',
      );
      expect(footnote).not.toHaveClass('rolloverItem');
      expect(footnote).not.toHaveClass('row');
    });
  });

  test('renders correctly without footnotes', async () => {
    permissionService.canUpdateRelease.mockResolvedValue(true);
    footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
    footnoteService.getFootnotes.mockResolvedValue([]);
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('Footnotes')).toBeInTheDocument();
    });

    expect(
      screen.getByRole('link', { name: 'Create footnote' }),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: 'Reorder footnotes' }),
    ).not.toBeInTheDocument();

    expect(
      screen.getByText('No footnotes have been created.'),
    ).toBeInTheDocument();
  });

  test('renders correctly with no footnoteMeta', async () => {
    permissionService.canUpdateRelease.mockResolvedValue(true);
    footnoteService.getFootnoteMeta.mockResolvedValue({ subjects: {} });
    footnoteService.getFootnotes.mockResolvedValue([]);
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('Footnotes')).toBeInTheDocument();
    });

    expect(
      screen.queryByRole('link', { name: 'Create footnote' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: 'Reorder footnotes' }),
    ).not.toBeInTheDocument();

    expect(
      screen.getByText(
        /Before footnotes can be created, relevant data files need to be uploaded./,
      ),
    ).toBeInTheDocument();
  });

  test('renders correctly with no update permissions', async () => {
    permissionService.canUpdateRelease.mockResolvedValue(false);
    footnoteService.getFootnoteMeta.mockResolvedValue(testFootnoteMeta);
    footnoteService.getFootnotes.mockResolvedValue(testFootnotes);
    renderPage();

    await waitFor(() => {
      expect(screen.getByText('Footnotes')).toBeInTheDocument();
    });

    expect(
      screen.queryByRole('link', { name: 'Create footnote' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: 'Reorder footnotes' }),
    ).not.toBeInTheDocument();

    expect(
      screen.getByText(
        'This release has been approved, and can no longer be updated.',
      ),
    ).toBeInTheDocument();

    expect(
      screen.getByTestId('Footnote - Footnote 1 content'),
    ).toBeInTheDocument();
    expect(
      screen.getByTestId('Footnote - Footnote 2 content'),
    ).toBeInTheDocument();
    expect(
      screen.getByTestId('Footnote - Footnote 3 content'),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole('link', { name: 'Edit footnote' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: 'Delete footnote' }),
    ).not.toBeInTheDocument();
  });
});

function renderPage() {
  const path = generatePath(releaseFootnotesRoute.fullPath, {
    publicationId: 'publication-1',
    releaseVersionId: 'release-1',
  });

  render(
    <TestRouterRenderer
      initialUrl={path}
      route={releaseFootnotesRoute.fullPath}
    >
      <ReleaseVersionContextProvider releaseVersion={testRelease}>
        <ReleaseFootnotesPage />
      </ReleaseVersionContextProvider>
    </TestRouterRenderer>,
  );
}
