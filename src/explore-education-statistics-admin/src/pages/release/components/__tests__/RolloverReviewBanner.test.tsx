import RolloverReviewBanner, {
  RolloverReviewBannerTab,
} from '@admin/pages/release/components/RolloverReviewBanner';
import { testRelease } from '@admin/pages/release/__data__/testRelease';
import { ReleaseVersionContextProvider } from '@admin/pages/release/contexts/ReleaseVersionContext';
import _releaseVersionService, {
  ReleaseVersion,
  RolloverReviewSummary,
} from '@admin/services/releaseVersionService';
import render from '@common-test/render';
import { screen, waitFor, within } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';

jest.mock('@admin/services/releaseVersionService');

const releaseVersionService = jest.mocked(_releaseVersionService);

describe('RolloverReviewBanner', () => {
  const rolloverRelease: ReleaseVersion = {
    ...testRelease,
    rolloverSourceReleaseLabel: 'Academic year 2024/25',
  };

  const nothingToReview: RolloverReviewSummary = {
    dataFilesNeedingReview: 0,
    dataBlocks: {
      awaitingDataFile: 0,
      dataFilesAwaited: 0,
      readyToValidate: 0,
    },
    footnotes: { awaitingDataFile: 0, dataFilesAwaited: 0, readyToValidate: 0 },
    checklist: {
      dataFilesNotUpdated: 0,
      dataBlocksNeedingReview: 0,
      footnotesNeedingReview: 0,
      contentSectionsNeedingText: 0,
      allResolved: true,
    },
  };

  test('renders nothing and does not fetch for a release that is not a rollover', () => {
    renderBanner('dataUploads', testRelease);

    expect(
      releaseVersionService.getRolloverReviewSummary,
    ).not.toHaveBeenCalled();
    expect(
      screen.queryByTestId('rollover-action-banner'),
    ).not.toBeInTheDocument();
  });

  describe('Data uploads tab', () => {
    test('shows how many data files still need review', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        dataFilesNeedingReview: 2,
      });

      renderBanner('dataUploads');

      const banner = await screen.findByTestId('rollover-action-banner');
      expect(
        within(banner).getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();
      expect(within(banner).getAllByRole('listitem')).toHaveLength(1);
      expect(banner).toHaveTextContent(
        '2 unchanged data files copied from Academic year 2024/25, please replace with the latest data',
      );
      expect(
        releaseVersionService.getRolloverReviewSummary,
      ).toHaveBeenCalledWith(rolloverRelease.id);
    });

    test('renders nothing once no data files need review', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        // Not shown on this tab.
        dataBlocks: {
          awaitingDataFile: 1,
          dataFilesAwaited: 1,
          readyToValidate: 1,
        },
      });

      renderBanner('dataUploads');

      await waitFor(() =>
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalled(),
      );
      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
    });
  });

  describe('Data blocks tab', () => {
    test('shows only the data file message when every data block is waiting on its data file', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        dataBlocks: {
          awaitingDataFile: 3,
          dataFilesAwaited: 1,
          readyToValidate: 0,
        },
      });

      renderBanner('dataBlocks');

      const banner = await screen.findByTestId('rollover-action-banner');
      expect(within(banner).getAllByRole('listitem')).toHaveLength(1);

      const link = within(banner).getByRole('link', {
        name: '1 unchanged data file copied from Academic year 2024/25, please validate before updating 3 data blocks',
      });
      expect(link).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data#data-uploads',
      );
    });

    test('shows only the data blocks message when none are waiting on a data file', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        dataBlocks: {
          awaitingDataFile: 0,
          dataFilesAwaited: 0,
          readyToValidate: 1,
        },
      });

      renderBanner('dataBlocks');

      const banner = await screen.findByTestId('rollover-action-banner');
      expect(within(banner).getAllByRole('listitem')).toHaveLength(1);
      expect(within(banner).queryByRole('link')).not.toBeInTheDocument();
      expect(banner).toHaveTextContent(
        '1 data block unchanged from rollover, please check highlighted data blocks',
      );
    });

    test('shows both messages when some data blocks are waiting and some are ready', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        dataBlocks: {
          awaitingDataFile: 3,
          dataFilesAwaited: 2,
          readyToValidate: 2,
        },
      });

      renderBanner('dataBlocks');

      const banner = await screen.findByTestId('rollover-action-banner');
      const items = within(banner).getAllByRole('listitem');
      expect(items).toHaveLength(2);
      expect(items[0]).toHaveTextContent(
        '2 unchanged data files copied from Academic year 2024/25, please validate before updating 3 data blocks',
      );
      expect(items[1]).toHaveTextContent(
        '2 data blocks unchanged from rollover, please check highlighted data blocks',
      );
    });

    test('renders nothing once no data blocks need review', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        dataFilesNeedingReview: 1,
      });

      renderBanner('dataBlocks');

      await waitFor(() =>
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalled(),
      );
      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
    });
  });

  describe('Footnotes tab', () => {
    test('shows only the data file message when every footnote is waiting on its data file', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        footnotes: {
          awaitingDataFile: 2,
          dataFilesAwaited: 1,
          readyToValidate: 0,
        },
      });

      renderBanner('footnotes');

      const banner = await screen.findByTestId('rollover-action-banner');
      expect(within(banner).getAllByRole('listitem')).toHaveLength(1);

      const link = within(banner).getByRole('link', {
        name: '1 unchanged data file copied from Academic year 2024/25, please validate before updating 2 footnotes',
      });
      expect(link).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data#data-uploads',
      );
    });

    test('shows only the footnotes message when none are waiting on a data file', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        footnotes: {
          awaitingDataFile: 0,
          dataFilesAwaited: 0,
          readyToValidate: 1,
        },
      });

      renderBanner('footnotes');

      const banner = await screen.findByTestId('rollover-action-banner');
      expect(within(banner).getAllByRole('listitem')).toHaveLength(1);
      expect(within(banner).queryByRole('link')).not.toBeInTheDocument();
      expect(banner).toHaveTextContent(
        '1 footnote unchanged from rollover, please check highlighted footnotes',
      );
    });

    test('shows both messages when some footnotes are waiting and some are ready', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        footnotes: {
          awaitingDataFile: 1,
          dataFilesAwaited: 2,
          readyToValidate: 4,
        },
      });

      renderBanner('footnotes');

      const banner = await screen.findByTestId('rollover-action-banner');
      const items = within(banner).getAllByRole('listitem');
      expect(items).toHaveLength(2);
      expect(
        within(items[0]).getByRole('link', {
          name: '2 unchanged data files copied from Academic year 2024/25, please validate before updating 1 footnote',
        }),
      ).toBeInTheDocument();
      expect(items[1]).toHaveTextContent(
        '4 footnotes unchanged from rollover, please check highlighted footnotes',
      );
    });

    test('renders nothing once no footnotes need review', async () => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        ...nothingToReview,
        // Not shown on this tab.
        dataFilesNeedingReview: 1,
        dataBlocks: {
          awaitingDataFile: 1,
          dataFilesAwaited: 1,
          readyToValidate: 1,
        },
      });

      renderBanner('footnotes');

      await waitFor(() =>
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalled(),
      );
      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
    });
  });

  function renderBanner(
    tab: RolloverReviewBannerTab,
    releaseVersion: ReleaseVersion = rolloverRelease,
  ) {
    render(
      <MemoryRouter>
        <ReleaseVersionContextProvider releaseVersion={releaseVersion}>
          <RolloverReviewBanner tab={tab} />
        </ReleaseVersionContextProvider>
      </MemoryRouter>,
    );
  }
});
