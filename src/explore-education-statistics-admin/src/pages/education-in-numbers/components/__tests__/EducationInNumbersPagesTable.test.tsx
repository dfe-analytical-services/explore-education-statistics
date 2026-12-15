import _educationInNumbersService, {
  EinSummary,
  EinSummaryWithPrevVersion,
} from '@admin/services/educationInNumbersService';
import baseRender from '@common-test/render';
import { screen, waitFor, within } from '@testing-library/react';
import React from 'react';
import noop from 'lodash/noop';
import { educationInNumbersListRoute } from '@admin/routes/routes';
import { educationInNumbersSummaryRoute } from '@admin/routes/educationInNumbersRoutes';
import TestRouterRenderer from '@admin/components/testing/TestRouterRenderer';
import { expectLocation } from '@admin/components/testing/TestLocationContext';
import EducationInNumbersPagesTable from '@admin/pages/education-in-numbers/components/EducationInNumbersPagesTable';

// Mock the service and the react-query hook
jest.mock('@admin/services/educationInNumbersService');

const educationInNumbersService = _educationInNumbersService as jest.Mocked<
  typeof _educationInNumbersService
>;
describe('EducationInNumbersPagesTable', () => {
  const testDraftPage: EinSummaryWithPrevVersion = {
    id: 'draft-page-id',
    title: 'Draft page',
    slug: 'draft-page',
    description: 'Draft page description',
    version: 0,
  };

  const testDraftAmendmentPage: EinSummaryWithPrevVersion = {
    id: 'draft-amendment-id',
    title: 'Draft amendment page',
    slug: 'draft-amendment-page',
    description: 'Draft amendment description',
    version: 2,
    previousVersionId: 'prev-version-id',
  };

  const testPublishedPage: EinSummaryWithPrevVersion = {
    id: 'published-page-id',
    title: 'Published page',
    slug: 'published-page',
    description: 'Published page description',
    published: '2025-04-21T10:30:00.0000000+00:00', // utc
    version: 1,
  };

  const testRootPage: EinSummaryWithPrevVersion = {
    id: 'root-page-id',
    title: 'Education in numbers',
    description: 'Root page description',
    version: 0,
  };

  const testPages = [testDraftPage, testDraftAmendmentPage, testPublishedPage];

  test('renders draft, draft amendment, and published rows correctly', async () => {
    render();

    const table = await screen.findByTestId('education-in-numbers-table');
    const rows = within(table).getAllByRole('row');
    expect(rows).toHaveLength(4); // 1 header row + 3 data rows

    // Check draft row
    const draftRow = within(table).getByRole('row', { name: /Draft page/ });
    const draftRowCells = within(draftRow).getAllByRole('cell');
    expect(draftRowCells).toHaveLength(6);
    expect(draftRowCells[0].textContent).toBe('Draft page');
    expect(draftRowCells[1].textContent).toBe('draft-page');
    expect(draftRowCells[2].textContent).toBe('Draft');
    expect(draftRowCells[3].textContent).toBe('Not yet published');
    expect(draftRowCells[4].textContent).toBe('0');
    expect(
      within(draftRowCells[5]).getByRole('link', { name: 'Edit' }),
    ).toBeInTheDocument();
    expect(
      within(draftRowCells[5]).getByRole('button', { name: 'Delete' }),
    ).toBeInTheDocument();

    // Check draft amendment row
    const amendmentRow = within(table).getByRole('row', {
      name: /Draft amendment page/,
    });
    const amendmentRowCells = within(amendmentRow).getAllByRole('cell');
    expect(amendmentRowCells).toHaveLength(6);
    expect(amendmentRowCells[0].textContent).toBe('Draft amendment page');
    expect(amendmentRowCells[1].textContent).toBe('draft-amendment-page');
    expect(amendmentRowCells[2].textContent).toBe('Draft amendment');
    expect(amendmentRowCells[3].textContent).toBe('Not yet published');
    expect(amendmentRowCells[4].textContent).toBe('2');
    expect(
      within(amendmentRowCells[5]).getByRole('link', {
        name: 'View currently published page',
      }),
    ).toBeInTheDocument();
    expect(
      within(amendmentRowCells[5]).getByRole('link', { name: 'Edit' }),
    ).toBeInTheDocument();
    expect(
      within(amendmentRowCells[5]).getByRole('button', {
        name: 'Cancel amendment',
      }),
    ).toBeInTheDocument();

    // Check published row
    const publishedRow = within(table).getByRole('row', {
      name: /Published page/,
    });
    const publishedRowCells = within(publishedRow).getAllByRole('cell');
    expect(publishedRowCells).toHaveLength(6);
    expect(publishedRowCells[0].textContent).toBe('Published page');
    expect(publishedRowCells[1].textContent).toBe('published-page');
    expect(publishedRowCells[2].textContent).toBe('Published');
    expect(publishedRowCells[3].textContent).toBe('11:30:00 - 21 April 2025'); // adjusted for BST
    expect(publishedRowCells[4].textContent).toBe('1');
    expect(
      within(publishedRowCells[5]).getByRole('link', { name: 'View' }),
    ).toBeInTheDocument();
    expect(
      within(publishedRowCells[5]).getByRole('button', {
        name: 'Create amendment',
      }),
    ).toBeInTheDocument();
  });

  test("'View currently published page' link navigates to the previous version's summary page", async () => {
    const { user } = render();

    const table = await screen.findByTestId('education-in-numbers-table');
    const row = within(table).getByRole('row', {
      name: /Draft amendment page/,
    });
    const link = within(row).getByRole('link', {
      name: 'View currently published page',
    });

    await user.click(link);

    await expectLocation('/education-in-numbers/prev-version-id/summary');
  });

  test('Edit/View link navigates to the correct summary page', async () => {
    const { user } = render();

    const table = await screen.findByTestId('education-in-numbers-table');

    // Test 'Edit' link
    const draftRow = within(table).getByRole('row', { name: /Draft page/ });
    await user.click(within(draftRow).getByRole('link', { name: 'Edit' }));
    await expectLocation('/education-in-numbers/draft-page-id/summary');

    // Test 'View' link
    const publishedRow = within(table).getByRole('row', {
      name: /Published page/,
    });
    await user.click(within(publishedRow).getByRole('link', { name: 'View' }));
    await waitFor(async () =>
      expectLocation('/education-in-numbers/published-page-id/summary'),
    );
  });

  test("'Create amendment' button calls service and navigates to the new summary page", async () => {
    const newAmendment: EinSummary = {
      id: 'new-amendment-id',
      title: 'Published page',
      slug: 'published-page',
      description: 'New amendment description',
      version: 2,
    };
    educationInNumbersService.createEducationInNumbersPageAmendment.mockResolvedValue(
      newAmendment,
    );
    const { user } = render();

    const table = await screen.findByTestId('education-in-numbers-table');
    const row = within(table).getByRole('row', { name: /Published page/ });
    await user.click(
      within(row).getByRole('button', { name: 'Create amendment' }),
    );
    expect(
      educationInNumbersService.createEducationInNumbersPageAmendment,
    ).toHaveBeenCalledWith('published-page-id');
    await expectLocation('/education-in-numbers/new-amendment-id/summary');
  });

  describe('reordering', () => {
    test('shows the reordering UI when `isReordering` is true', async () => {
      baseRender(
        <TestRouterRenderer
          initialUrl={educationInNumbersListRoute.fullPath}
          route={educationInNumbersListRoute.fullPath}
          routes={[educationInNumbersSummaryRoute.fullPath]}
        >
          <EducationInNumbersPagesTable
            onCancelReordering={noop}
            onConfirmReordering={noop}
            onDelete={noop}
            pages={testPages}
            isReordering
          />
        </TestRouterRenderer>,
      );

      expect(
        screen.getByRole('button', { name: 'Confirm order' }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('button', { name: 'Cancel reordering' }),
      ).toBeInTheDocument();

      expect(
        screen.queryByRole('link', { name: 'Edit' }),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('button', { name: 'Delete' }),
      ).not.toBeInTheDocument();
    });

    test('does not include the root page in the reorderable list', () => {
      renderReordering({ pages: [testRootPage, ...testPages] });

      const items = within(screen.getByRole('list')).getAllByRole('listitem');
      expect(items).toHaveLength(3);
      expect(items[0]).toHaveTextContent('Draft page');
      expect(items[1]).toHaveTextContent('Draft amendment page');
      expect(items[2]).toHaveTextContent('Published page');

      expect(
        screen.queryByText('Education in numbers'),
      ).not.toBeInTheDocument();
    });

    test('keeps the root page first when confirming a new order', async () => {
      const onConfirmReordering = jest.fn();
      const { user } = renderReordering({
        pages: [testRootPage, ...testPages],
        onConfirmReordering,
      });

      await user.click(
        screen.getByRole('button', { name: 'Move Draft page down' }),
      );
      await user.click(screen.getByRole('button', { name: 'Confirm order' }));

      expect(onConfirmReordering).toHaveBeenCalledWith([
        'root-page-id',
        'draft-amendment-id',
        'draft-page-id',
        'published-page-id',
      ]);
    });

    test('keeps the root page first when it is not first in the provided pages', async () => {
      const onConfirmReordering = jest.fn();
      const { user } = renderReordering({
        pages: [testDraftPage, testRootPage, testPublishedPage],
        onConfirmReordering,
      });

      await user.click(
        screen.getByRole('button', { name: 'Move Draft page down' }),
      );
      await user.click(screen.getByRole('button', { name: 'Confirm order' }));

      expect(onConfirmReordering).toHaveBeenCalledWith([
        'root-page-id',
        'published-page-id',
        'draft-page-id',
      ]);
    });

    function renderReordering({
      pages,
      onConfirmReordering = noop,
    }: {
      pages: EinSummaryWithPrevVersion[];
      onConfirmReordering?: (pageIds: string[]) => void;
    }) {
      return baseRender(
        <TestRouterRenderer
          initialUrl={educationInNumbersListRoute.fullPath}
          route={educationInNumbersListRoute.fullPath}
          routes={[educationInNumbersSummaryRoute.fullPath]}
        >
          <EducationInNumbersPagesTable
            onCancelReordering={noop}
            onConfirmReordering={onConfirmReordering}
            onDelete={noop}
            pages={pages}
            isReordering
          />
        </TestRouterRenderer>,
      );
    }
  });

  test('renders the root page first, without a delete button', async () => {
    baseRender(
      <TestRouterRenderer
        initialUrl={educationInNumbersSummaryRoute.fullPath}
        route={educationInNumbersSummaryRoute.fullPath}
      >
        <EducationInNumbersPagesTable
          onCancelReordering={noop}
          onConfirmReordering={noop}
          onDelete={noop}
          pages={[testDraftPage, testRootPage, testPublishedPage]}
          isReordering={false}
        />
      </TestRouterRenderer>,
    );

    const table = await screen.findByTestId('education-in-numbers-table');
    const rows = within(table).getAllByRole('row');
    expect(rows).toHaveLength(4);

    const rootRowCells = within(rows[1]).getAllByRole('cell');
    expect(rootRowCells[0]).toHaveTextContent('Education in numbers');
    expect(rootRowCells[1]).toHaveTextContent('N/A');
    expect(
      within(rootRowCells[5]).queryByRole('button', { name: 'Delete' }),
    ).not.toBeInTheDocument();

    expect(within(rows[2]).getAllByRole('cell')[0]).toHaveTextContent(
      'Draft page',
    );
    expect(within(rows[3]).getAllByRole('cell')[0]).toHaveTextContent(
      'Published page',
    );
  });

  function render() {
    return baseRender(
      <TestRouterRenderer
        initialUrl={educationInNumbersSummaryRoute.fullPath}
        route={educationInNumbersSummaryRoute.fullPath}
      >
        <EducationInNumbersPagesTable
          onCancelReordering={noop}
          onConfirmReordering={noop}
          onDelete={noop}
          pages={testPages}
          isReordering={false}
        />
      </TestRouterRenderer>,
    );
  }
});
