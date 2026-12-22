import ReleaseDataBlocksPage from '@admin/pages/release/datablocks/ReleaseDataBlocksPage';
import { releaseDataBlocksRoute } from '@admin/routes/releaseRoutes';
import _dataBlockService, {
  DeleteDataBlockPlan,
  ReleaseDataBlockSummary,
} from '@admin/services/dataBlockService';
import _featuredTableService, {
  FeaturedTable,
} from '@admin/services/featuredTableService';
import _permissionService from '@admin/services/permissionService';
import render from '@common-test/render';
import { testRelease } from '@admin/pages/release/__data__/testRelease';
import { ReleaseVersionContextProvider } from '@admin/pages/release/contexts/ReleaseVersionContext';
import { waitFor } from '@testing-library/dom';
import { screen, within } from '@testing-library/react';
import React from 'react';
import { generatePath } from 'react-router';
import TestRouterRenderer from '@admin/components/testing/TestRouterRenderer';

jest.mock('@admin/services/dataBlockService');
jest.mock('@admin/services/featuredTableService');
jest.mock('@admin/services/permissionService');

const dataBlockService = _dataBlockService as jest.Mocked<
  typeof _dataBlockService
>;
const featuredTableService = _featuredTableService as jest.Mocked<
  typeof _featuredTableService
>;
const permissionService = _permissionService as jest.Mocked<
  typeof _permissionService
>;

describe('ReleaseDataBlocksPage', () => {
  const testDataBlocks: ReleaseDataBlockSummary[] = [
    {
      id: 'block-1',
      name: 'Block 1',
      created: undefined,
      heading: 'Block 1 heading',
      source: 'Block 1 source',
      dataSetTitle: 'Data set 1',
      inContent: true,
      chartsCount: 1,
    },
    {
      id: 'block-2',
      name: 'Block 2',
      created: '2021-01-01T15:00:00.0000000',
      heading: 'Block 2 heading',
      source: 'Block 2 source',
      dataSetTitle: 'Data set 2',
      inContent: false,
      chartsCount: 0,
    },
    {
      id: 'block-3',
      name: 'Block 3',
      created: '2021-01-01T15:00:00.0000000',
      heading: 'Block 3 heading',
      source: 'Block 3 source',
      dataSetTitle: 'Data set 3',
      inContent: false,
      chartsCount: 0,
    },
    {
      id: 'block-4',
      name: 'Block 4',
      created: '2021-02-01T15:00:00.0000000',
      heading: 'Block 4 heading',
      source: 'Block 4 source',
      dataSetTitle: 'A data set 4',
      inContent: false,
      chartsCount: 0,
    },
  ];

  const testFeaturedTables: FeaturedTable[] = [
    {
      id: 'featured-1',
      dataBlockVersionId: 'block-1',
      dataBlockId: 'block-1',
      description: 'Featured 1 description',
      name: 'Featured 1',
      order: 0,
    },
    {
      id: 'featured-2',
      dataBlockVersionId: 'block-3',
      dataBlockId: 'block-3',
      description: 'Featured 2 description',
      name: 'Featured 3',
      order: 1,
    },
  ];

  const testBlock1DeletePlan: DeleteDataBlockPlan = {
    dependentDataBlocks: [
      {
        name: 'Block 1',
        contentSectionHeading: 'Section 1',
        infographicFilesInfo: [],
        isKeyStatistic: true,
        featuredTable: {
          name: 'Featured 1',
          description: 'Featured 1 description',
        },
      },
    ],
  };

  beforeEach(() => {
    permissionService.canUpdateRelease.mockResolvedValue(true);
  });

  test('renders featured tables and data blocks correctly', async () => {
    dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
    featuredTableService.listFeaturedTables.mockResolvedValue(
      testFeaturedTables,
    );

    renderPage();

    await waitFor(() => {
      expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
    });

    const featuredTablesTable = within(screen.getByTestId('featuredTables'));
    const featuredTablesRows = featuredTablesTable.getAllByRole('row');
    expect(featuredTablesRows).toHaveLength(3);

    const featuredTablesRow1Cells = within(featuredTablesRows[1]).getAllByRole(
      'cell',
    );
    expect(featuredTablesRow1Cells).toHaveLength(7);
    expect(featuredTablesRow1Cells[0]).toHaveTextContent('Block 1');
    expect(featuredTablesRow1Cells[1]).toHaveTextContent('Data set 1');
    expect(featuredTablesRow1Cells[2]).toHaveTextContent('Yes');
    expect(featuredTablesRow1Cells[3]).toHaveTextContent('Yes');
    expect(featuredTablesRow1Cells[4]).toHaveTextContent('Featured 1');
    expect(featuredTablesRow1Cells[5]).toHaveTextContent('Not available');
    expect(
      within(featuredTablesRow1Cells[6]).getByRole('link', {
        name: 'Edit block',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-1',
    );
    expect(
      within(featuredTablesRow1Cells[6]).getByRole('button', {
        name: 'Delete block',
      }),
    ).toBeInTheDocument();

    const featuredTablesRow2Cells = within(featuredTablesRows[2]).getAllByRole(
      'cell',
    );
    expect(featuredTablesRow2Cells).toHaveLength(7);
    expect(featuredTablesRow2Cells[0]).toHaveTextContent('Block 3');
    expect(featuredTablesRow2Cells[1]).toHaveTextContent('Data set 3');
    expect(featuredTablesRow2Cells[2]).toHaveTextContent('No');
    expect(featuredTablesRow2Cells[3]).toHaveTextContent('No');
    expect(featuredTablesRow2Cells[4]).toHaveTextContent('Featured 3');
    expect(featuredTablesRow2Cells[5]).toHaveTextContent(
      '1 January 2021 15:00',
    );
    expect(
      within(featuredTablesRow2Cells[6]).getByRole('link', {
        name: 'Edit block',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-3',
    );
    expect(
      within(featuredTablesRow2Cells[6]).getByRole('button', {
        name: 'Delete block',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('button', { name: 'Reorder featured tables' }),
    ).toBeInTheDocument();

    const dataBlocksTable = within(screen.getByTestId('dataBlocks'));
    const dataBlocksRows = dataBlocksTable.getAllByRole('row');
    expect(dataBlocksRows).toHaveLength(3);

    const dataBlocksRow1Cells = within(dataBlocksRows[1]).getAllByRole('cell');
    expect(dataBlocksRow1Cells).toHaveLength(6);
    expect(dataBlocksRow1Cells[0]).toHaveTextContent('Block 2');
    expect(dataBlocksRow1Cells[1]).toHaveTextContent('Data set 2');
    expect(dataBlocksRow1Cells[2]).toHaveTextContent('No');
    expect(dataBlocksRow1Cells[3]).toHaveTextContent('No');
    expect(dataBlocksRow1Cells[4]).toHaveTextContent('1 January 2021 15:00');
    expect(
      within(dataBlocksRow1Cells[5]).getByRole('link', { name: 'Edit block' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-2',
    );
    expect(
      within(dataBlocksRow1Cells[5]).getByRole('button', {
        name: 'Delete block',
      }),
    ).toBeInTheDocument();

    const dataBlocksRow2Cells = within(dataBlocksRows[2]).getAllByRole('cell');
    expect(dataBlocksRow2Cells).toHaveLength(6);
    expect(dataBlocksRow2Cells[0]).toHaveTextContent('Block 4');
    expect(dataBlocksRow2Cells[1]).toHaveTextContent('A data set 4');
    expect(dataBlocksRow2Cells[2]).toHaveTextContent('No');
    expect(dataBlocksRow2Cells[3]).toHaveTextContent('No');
    expect(dataBlocksRow2Cells[4]).toHaveTextContent('1 February 2021 15:00');
    expect(
      within(dataBlocksRow2Cells[5]).getByRole('link', { name: 'Edit block' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-4',
    );
    expect(
      within(dataBlocksRow2Cells[5]).getByRole('button', {
        name: 'Delete block',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('link', { name: 'Create data block' }),
    ).toBeInTheDocument();
  });

  test('renders page correctly when release cannot be updated', async () => {
    permissionService.canUpdateRelease.mockResolvedValue(false);
    dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
    featuredTableService.listFeaturedTables.mockResolvedValue(
      testFeaturedTables,
    );

    renderPage();

    await waitFor(() => {
      expect(
        screen.getByText(
          /This release has been approved, and can no longer be updated/,
        ),
      ).toBeInTheDocument();
    });

    const featuredTablesTable = within(screen.getByTestId('featuredTables'));
    const featuredTablesRows = featuredTablesTable.getAllByRole('row');
    expect(featuredTablesRows).toHaveLength(3);

    const featuredTablesRow1Cells = within(featuredTablesRows[1]).getAllByRole(
      'cell',
    );
    expect(featuredTablesRow1Cells).toHaveLength(7);
    expect(featuredTablesRow1Cells[0]).toHaveTextContent('Block 1');
    expect(featuredTablesRow1Cells[1]).toHaveTextContent('Data set 1');
    expect(featuredTablesRow1Cells[2]).toHaveTextContent('Yes');
    expect(featuredTablesRow1Cells[3]).toHaveTextContent('Yes');
    expect(featuredTablesRow1Cells[4]).toHaveTextContent('Featured 1');
    expect(featuredTablesRow1Cells[5]).toHaveTextContent('Not available');
    expect(
      within(featuredTablesRow1Cells[6]).queryByRole('link', {
        name: 'Edit block',
      }),
    ).not.toBeInTheDocument();
    expect(
      within(featuredTablesRow1Cells[6]).queryByRole('button', {
        name: 'Delete block',
      }),
    ).not.toBeInTheDocument();

    const featuredTablesRow2Cells = within(featuredTablesRows[2]).getAllByRole(
      'cell',
    );
    expect(featuredTablesRow2Cells).toHaveLength(7);
    expect(featuredTablesRow2Cells[0]).toHaveTextContent('Block 3');
    expect(featuredTablesRow2Cells[1]).toHaveTextContent('Data set 3');
    expect(featuredTablesRow2Cells[2]).toHaveTextContent('No');
    expect(featuredTablesRow2Cells[3]).toHaveTextContent('No');
    expect(featuredTablesRow2Cells[4]).toHaveTextContent('Featured 3');
    expect(featuredTablesRow2Cells[5]).toHaveTextContent(
      '1 January 2021 15:00',
    );
    expect(
      within(featuredTablesRow2Cells[6]).queryByRole('link', {
        name: 'Edit block',
      }),
    ).not.toBeInTheDocument();
    expect(
      within(featuredTablesRow2Cells[6]).queryByRole('button', {
        name: 'Delete block',
      }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole('button', { name: 'Reorder featured tables' }),
    ).not.toBeInTheDocument();

    const dataBlocksTable = within(screen.getByTestId('dataBlocks'));
    const dataBlocksRows = dataBlocksTable.getAllByRole('row');
    expect(dataBlocksRows).toHaveLength(3);

    const dataBlocksRow1Cells = within(dataBlocksRows[1]).getAllByRole('cell');
    expect(dataBlocksRow1Cells).toHaveLength(6);
    expect(dataBlocksRow1Cells[0]).toHaveTextContent('Block 2');
    expect(dataBlocksRow1Cells[1]).toHaveTextContent('Data set 2');
    expect(dataBlocksRow1Cells[2]).toHaveTextContent('No');
    expect(dataBlocksRow1Cells[3]).toHaveTextContent('No');
    expect(dataBlocksRow1Cells[4]).toHaveTextContent('1 January 2021 15:00');
    expect(
      within(dataBlocksRow1Cells[5]).queryByRole('link', {
        name: 'Edit block',
      }),
    ).not.toBeInTheDocument();
    expect(
      within(dataBlocksRow1Cells[5]).queryByRole('button', {
        name: 'Delete block',
      }),
    ).not.toBeInTheDocument();

    const dataBlocksRow2Cells = within(dataBlocksRows[2]).getAllByRole('cell');
    expect(dataBlocksRow2Cells).toHaveLength(6);
    expect(dataBlocksRow2Cells[0]).toHaveTextContent('Block 4');
    expect(dataBlocksRow2Cells[1]).toHaveTextContent('A data set 4');
    expect(dataBlocksRow2Cells[2]).toHaveTextContent('No');
    expect(dataBlocksRow2Cells[3]).toHaveTextContent('No');
    expect(dataBlocksRow2Cells[4]).toHaveTextContent('1 February 2021 15:00');
    expect(
      within(dataBlocksRow2Cells[5]).queryByRole('link', {
        name: 'Edit block',
      }),
    ).not.toBeInTheDocument();
    expect(
      within(dataBlocksRow2Cells[5]).queryByRole('button', {
        name: 'Delete block',
      }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole('link', { name: 'Create data block' }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole('link', { name: 'Go to table tool' }),
    ).toBeInTheDocument();
  });

  test('renders an extra "Create data block" button when there are more than 5 blocks', async () => {
    dataBlockService.listDataBlocks.mockResolvedValue([
      ...testDataBlocks,
      {
        dataSetTitle: 'Data set title 5',
        id: 'block-5',
        name: 'Block 5',
        created: '2021-02-01T15:00:00.0000000',
        heading: 'Block 5 heading',
        source: 'Block 5 source',
        inContent: false,
        chartsCount: 0,
      },
      {
        dataSetTitle: 'Data set title 6',
        id: 'block-6',
        name: 'Block 6',
        created: '2021-02-01T15:00:00.0000000',
        heading: 'Block 6 heading',
        source: 'Block 6 source',
        inContent: false,
        chartsCount: 0,
      },
    ]);
    featuredTableService.listFeaturedTables.mockResolvedValue(
      testFeaturedTables,
    );

    renderPage();

    await waitFor(() => {
      expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
    });

    expect(
      screen.getAllByRole('link', { name: 'Create data block' }),
    ).toHaveLength(2);
  });

  describe('deleting a data block', () => {
    test('clicking `Delete block` button shows modal', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
      dataBlockService.getDeleteBlockPlan.mockResolvedValue(
        testBlock1DeletePlan,
      );
      featuredTableService.listFeaturedTables.mockResolvedValue(
        testFeaturedTables,
      );

      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(dataBlockService.getDeleteBlockPlan).toHaveBeenCalledTimes(0);

      const buttons = screen.getAllByRole('button', { name: 'Delete block' });

      await user.click(buttons[0]);

      await waitFor(() => {
        expect(screen.getByRole('dialog')).toBeInTheDocument();
      });

      expect(dataBlockService.getDeleteBlockPlan).toHaveBeenCalledTimes(1);

      const modal = within(screen.getByRole('dialog'));

      expect(modal.getByTestId('deleteDataBlock-name')).toHaveTextContent(
        'Block 1',
      );
      expect(
        modal.getByTestId('deleteDataBlock-contentSectionHeading'),
      ).toHaveTextContent('Section 1');
    });

    test('clicking `Cancel` button hides modal', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
      dataBlockService.getDeleteBlockPlan.mockResolvedValue(
        testBlock1DeletePlan,
      );
      featuredTableService.listFeaturedTables.mockResolvedValue(
        testFeaturedTables,
      );

      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      const buttons = screen.getAllByRole('button', { name: 'Delete block' });

      await user.click(buttons[0]);

      await waitFor(() => {
        expect(screen.getByRole('dialog')).toBeInTheDocument();
      });

      const modal = within(screen.getByRole('dialog'));

      await user.click(modal.getByRole('button', { name: 'Cancel' }));

      await waitFor(() => {
        expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      });
    });

    test('clicking `Confirm` button hides modal and deletes data block', async () => {
      dataBlockService.listDataBlocks
        .mockResolvedValueOnce(testDataBlocks)
        .mockResolvedValue(
          testDataBlocks.filter(block => block.id !== 'block-1'),
        );
      dataBlockService.getDeleteBlockPlan.mockResolvedValue(
        testBlock1DeletePlan,
      );
      featuredTableService.listFeaturedTables
        .mockResolvedValueOnce(testFeaturedTables)
        .mockResolvedValue(
          testFeaturedTables.filter(
            table => table.dataBlockVersionId !== 'block-1',
          ),
        );

      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      const buttons = screen.getAllByRole('button', { name: 'Delete block' });

      await user.click(buttons[0]);

      await waitFor(() => {
        expect(screen.getByRole('dialog')).toBeInTheDocument();
      });

      const modal = within(screen.getByRole('dialog'));

      await user.click(modal.getByRole('button', { name: 'Confirm' }));

      await waitFor(() => {
        expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      });

      expect(dataBlockService.deleteDataBlock).toHaveBeenCalledTimes(1);
      expect(dataBlockService.deleteDataBlock).toHaveBeenCalledWith(
        'release-1',
        'block-1',
      );

      expect(dataBlockService.listDataBlocks).toHaveBeenCalledTimes(2);
      expect(featuredTableService.listFeaturedTables).toHaveBeenCalledTimes(2);

      const featuredTablesTable = within(screen.getByTestId('featuredTables'));
      const featuredTablesRows = featuredTablesTable.getAllByRole('row');
      expect(featuredTablesRows).toHaveLength(2);

      const featuredTablesRow1Cells = within(
        featuredTablesRows[1],
      ).getAllByRole('cell');
      expect(featuredTablesRow1Cells).toHaveLength(7);
      expect(featuredTablesRow1Cells[0]).toHaveTextContent('Block 3');
      expect(featuredTablesRow1Cells[1]).toHaveTextContent('Data set 3');
      expect(featuredTablesRow1Cells[2]).toHaveTextContent('No');
      expect(featuredTablesRow1Cells[3]).toHaveTextContent('No');
      expect(featuredTablesRow1Cells[4]).toHaveTextContent('Featured 3');
      expect(featuredTablesRow1Cells[5]).toHaveTextContent(
        '1 January 2021 15:00',
      );
      expect(
        within(featuredTablesRow1Cells[6]).getByRole('link', {
          name: 'Edit block',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data-blocks/block-3',
      );
      expect(
        within(featuredTablesRow1Cells[6]).getByRole('button', {
          name: 'Delete block',
        }),
      ).toBeInTheDocument();
    });
  });

  describe('rollover status', () => {
    const rolloverDataBlocks: ReleaseDataBlockSummary[] = [
      {
        ...testDataBlocks[0],
        rolloverStatus: {
          status: 'ValidationRequired',
          pendingDataFileIds: [],
        },
      },
      testDataBlocks[2],
      {
        ...testDataBlocks[1],
        rolloverStatus: {
          status: 'DataFilePending',
          pendingDataFileIds: ['file-1', 'file-2'],
        },
      },
      {
        ...testDataBlocks[3],
        rolloverStatus: {
          status: 'ValidationRequired',
          pendingDataFileIds: [],
        },
      },
    ];

    test('shows each data block’s status, and only a link to its data files when they are pending', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(rolloverDataBlocks);
      featuredTableService.listFeaturedTables.mockResolvedValue([]);

      renderPage();

      const dataBlocksTable = await screen.findByTestId('dataBlocks');

      expect(
        within(dataBlocksTable).getByRole('columnheader', {
          name: 'Rollover status',
        }),
      ).toBeInTheDocument();

      const rows = within(dataBlocksTable).getAllByRole('row');
      expect(rows).toHaveLength(5);

      const pendingRow = rows[2];
      const pendingCells = within(pendingRow).getAllByRole('cell');
      expect(pendingCells[0]).toHaveTextContent('Block 2');
      expect(pendingCells[5]).toHaveTextContent('Data file pending');
      expect(
        within(pendingCells[6]).getByRole('link', {
          name: 'Validate data file',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data?highlightDataFile=file-1,file-2#data-uploads',
      );
      expect(
        within(pendingCells[6]).queryByRole('link', { name: 'Edit block' }),
      ).not.toBeInTheDocument();
      expect(
        within(pendingCells[6]).queryByRole('button', {
          name: 'Delete block',
        }),
      ).not.toBeInTheDocument();
      expect(pendingRow).not.toHaveClass('validationRequired');

      const notRolledOverCells = within(rows[3]).getAllByRole('cell');
      expect(notRolledOverCells[0]).toHaveTextContent('Block 3');
      expect(notRolledOverCells[5]).toHaveTextContent('N/A');
      expect(rows[3]).not.toHaveClass('validationRequired');

      const validationRequiredRow = rows[4];
      const validationRequiredCells = within(
        validationRequiredRow,
      ).getAllByRole('cell');
      expect(validationRequiredCells[0]).toHaveTextContent('Block 4');
      expect(validationRequiredCells[5]).toHaveTextContent(
        'Validation required',
      );
      expect(
        within(validationRequiredCells[6]).getByRole('link', {
          name: 'Edit block',
        }),
      ).toBeInTheDocument();
      expect(
        within(validationRequiredCells[6]).getByRole('button', {
          name: 'Delete block',
        }),
      ).toBeInTheDocument();
      expect(validationRequiredRow).toHaveClass('validationRequired');
    });

    test('a validated data block shows its validated status and keeps its normal actions', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue([
        {
          ...testDataBlocks[0],
          rolloverStatus: {
            status: 'ValidatedWithChanges',
            pendingDataFileIds: [],
          },
        },
      ]);
      featuredTableService.listFeaturedTables.mockResolvedValue([]);

      renderPage();

      const dataBlocksTable = await screen.findByTestId('dataBlocks');

      const validatedRow = within(dataBlocksTable).getAllByRole('row')[1];
      const validatedCells = within(validatedRow).getAllByRole('cell');
      expect(validatedCells[0]).toHaveTextContent('Block 1');
      expect(validatedCells[5]).toHaveTextContent('Validated: with changes');
      expect(
        within(validatedCells[6]).getByRole('link', { name: 'Edit block' }),
      ).toBeInTheDocument();
      expect(
        within(validatedCells[6]).getByRole('button', {
          name: 'Delete block',
        }),
      ).toBeInTheDocument();
      expect(validatedRow).not.toHaveClass('validationRequired');
    });

    test('shows the status column on each table only if that table has a status to show', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(rolloverDataBlocks);
      // Featured: Block 3, which has no status. Unfeatured: Blocks 1, 2 and 4.
      featuredTableService.listFeaturedTables.mockResolvedValue([
        testFeaturedTables[1],
      ]);

      renderPage();

      const featuredTablesTable = await screen.findByTestId('featuredTables');

      expect(
        within(featuredTablesTable).queryByRole('columnheader', {
          name: 'Rollover status',
        }),
      ).not.toBeInTheDocument();
      expect(
        within(screen.getByTestId('dataBlocks')).getByRole('columnheader', {
          name: 'Rollover status',
        }),
      ).toBeInTheDocument();
    });

    test('shows each featured table’s status', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(rolloverDataBlocks);
      featuredTableService.listFeaturedTables.mockResolvedValue(
        testFeaturedTables,
      );

      renderPage();

      const featuredTablesTable = await screen.findByTestId('featuredTables');

      expect(
        within(featuredTablesTable).getByRole('columnheader', {
          name: 'Rollover status',
        }),
      ).toBeInTheDocument();

      const rows = within(featuredTablesTable).getAllByRole('row');

      const block1Cells = within(rows[1]).getAllByRole('cell');
      expect(block1Cells[0]).toHaveTextContent('Block 1');
      expect(block1Cells[6]).toHaveTextContent('Validation required');
      expect(rows[1]).toHaveClass('validationRequired');

      const block3Cells = within(rows[2]).getAllByRole('cell');
      expect(block3Cells[0]).toHaveTextContent('Block 3');
      expect(block3Cells[6]).toHaveTextContent('N/A');
      expect(rows[2]).not.toHaveClass('validationRequired');
    });

    test('does not show the status column when no data block has a status', async () => {
      dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
      featuredTableService.listFeaturedTables.mockResolvedValue(
        testFeaturedTables,
      );

      renderPage();

      await screen.findByTestId('dataBlocks');

      expect(
        screen.queryByRole('columnheader', { name: 'Rollover status' }),
      ).not.toBeInTheDocument();
    });
  });

  describe('sorting data blocks', () => {
    const getDataBlockNames = () =>
      within(screen.getByTestId('dataBlocks'))
        .getAllByRole('row')
        .slice(1)
        .map(row => within(row).getAllByRole('cell')[0].textContent);

    beforeEach(() => {
      dataBlockService.listDataBlocks.mockResolvedValue(testDataBlocks);
      featuredTableService.listFeaturedTables.mockResolvedValue([]);
    });

    test('sorts by name in ascending order by default', async () => {
      renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      expect(getDataBlockNames()).toEqual([
        'Block 1',
        'Block 2',
        'Block 3',
        'Block 4',
      ]);

      const nameHeader = screen.getByRole('columnheader', {
        name: /Data block/,
      });
      expect(nameHeader).toHaveAttribute('aria-sort', 'ascending');
      expect(
        screen.getByRole('columnheader', { name: /Data file/ }),
      ).toHaveAttribute('aria-sort', 'none');
    });

    test('clicking the data block control toggles to descending order', async () => {
      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      await user.click(screen.getByRole('button', { name: /Data block/ }));

      expect(getDataBlockNames()).toEqual([
        'Block 4',
        'Block 3',
        'Block 2',
        'Block 1',
      ]);
      expect(
        screen.getByRole('columnheader', { name: /Data block/ }),
      ).toHaveAttribute('aria-sort', 'descending');
      expect(
        screen.getByRole('columnheader', { name: /Data file/ }),
      ).toHaveAttribute('aria-sort', 'none');
    });

    test('clicking the data file control sorts by data set title', async () => {
      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      await user.click(screen.getByRole('button', { name: /Data file/ }));

      expect(getDataBlockNames()).toEqual([
        'Block 4',
        'Block 1',
        'Block 2',
        'Block 3',
      ]);
      expect(
        screen.getByRole('columnheader', { name: /Data file/ }),
      ).toHaveAttribute('aria-sort', 'ascending');

      await user.click(screen.getByRole('button', { name: /Data file/ }));

      expect(getDataBlockNames()).toEqual([
        'Block 3',
        'Block 2',
        'Block 1',
        'Block 4',
      ]);
      expect(
        screen.getByRole('columnheader', { name: /Data file/ }),
      ).toHaveAttribute('aria-sort', 'descending');
    });

    test('clicking the in content control sorts by in content', async () => {
      const { user } = renderPage();

      await waitFor(() => {
        expect(screen.getByTestId('dataBlocks')).toBeInTheDocument();
      });

      await user.click(screen.getByRole('button', { name: /In content/ }));

      expect(getDataBlockNames()).toEqual([
        'Block 2',
        'Block 3',
        'Block 4',
        'Block 1',
      ]);
      expect(
        screen.getByRole('columnheader', { name: /In content/ }),
      ).toHaveAttribute('aria-sort', 'ascending');

      await user.click(screen.getByRole('button', { name: /In content/ }));

      expect(getDataBlockNames()).toEqual([
        'Block 1',
        'Block 2',
        'Block 3',
        'Block 4',
      ]);
      expect(
        screen.getByRole('columnheader', { name: /In content/ }),
      ).toHaveAttribute('aria-sort', 'descending');
    });
  });

  const renderPage = () => {
    return render(
      <TestRouterRenderer
        initialUrl={generatePath(releaseDataBlocksRoute.fullPath, {
          releaseVersionId: 'release-1',
          publicationId: 'publication-1',
        })}
        route={releaseDataBlocksRoute.fullPath}
      >
        <ReleaseVersionContextProvider releaseVersion={testRelease}>
          <ReleaseDataBlocksPage />
        </ReleaseVersionContextProvider>
      </TestRouterRenderer>,
    );
  };
});
