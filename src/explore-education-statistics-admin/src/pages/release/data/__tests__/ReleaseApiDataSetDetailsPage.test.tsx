import { AuthContextTestProvider, User } from '@admin/contexts/AuthContext';
import { testRelease as testBaseRelease } from '@admin/pages/release/__data__/testRelease';
import ReleaseApiDataSetDetailsPage from '@admin/pages/release/data/ReleaseApiDataSetDetailsPage';
import { ReleaseVersionContextProvider } from '@admin/pages/release/contexts/ReleaseVersionContext';
import { releaseApiDataSetDetailsRoute } from '@admin/routes/releaseRoutes';
import _apiDataSetService, {
  ApiDataSet,
  ApiDataSetDraftVersion,
  ApiDataSetLiveVersion,
} from '@admin/services/apiDataSetService';
import _apiDataSetVersionService from '@admin/services/apiDataSetVersionService';
import { GlobalPermissions } from '@admin/services/authService';
import { ReleaseVersion } from '@admin/services/releaseVersionService';
import render from '@common-test/render';
import { act, screen, waitFor, within } from '@testing-library/react';
import React from 'react';
import { generatePath } from 'react-router';
import TestRouterRenderer from '@admin/components/testing/TestRouterRenderer';

jest.mock('@admin/services/apiDataSetService');
jest.mock('@admin/services/apiDataSetVersionService');

const apiDataSetService = jest.mocked(_apiDataSetService);
const apiDataSetVersionService = jest.mocked(_apiDataSetVersionService);

describe('ReleaseApiDataSetDetailsPage', () => {
  const testBauUser: User = {
    id: 'user-id-1',
    name: 'BAU user',
    permissions: {
      isBauUser: true,
      canManagePublicApiDataSets: true,
    } as GlobalPermissions,
  };

  const testAnalystUser: User = {
    id: 'user-id-1',
    name: 'Analyst user',
    permissions: {
      isBauUser: false,
      canManagePublicApiDataSets: false,
    } as GlobalPermissions,
  };

  const testLiveRelease: ReleaseVersion = {
    ...testBaseRelease,
    id: 'release-1-id',
    title: 'ReleaseVersion 1',
  };

  const testDraftRelease: ReleaseVersion = {
    ...testBaseRelease,
    id: 'release-2-id',
    title: 'ReleaseVersion 2',
  };

  const testDataSet: ApiDataSet = {
    id: 'data-set-id',
    title: 'Data set title',
    summary: 'Data set summary',
    status: 'Published',
    previousReleaseIds: ['release-id'],
  };

  const testLiveVersion: ApiDataSetLiveVersion = {
    id: 'live-version-id',
    version: '1.1',
    type: 'Minor',
    status: 'Published',
    totalResults: 10_000,
    published: '2024-03-01T09:30:00+00:00',
    releaseVersion: {
      id: testLiveRelease.id,
      title: testLiveRelease.title,
    },
    file: {
      id: 'live-file-id',
      title: 'Test live file',
    },
    filters: ['Test live filter'],
    geographicLevels: ['National', 'Local authority'],
    indicators: ['Test live indicator'],
    timePeriods: {
      start: '2018',
      end: '2023',
    },
  };

  const testProcessingVersion: ApiDataSetDraftVersion = {
    id: 'processing-version-id',
    version: '2.0',
    status: 'Processing',
    type: 'Minor',
    totalResults: 0,
    releaseVersion: {
      id: testDraftRelease.id,
      title: testDraftRelease.title,
    },
    file: {
      id: 'processing-file-id',
      title: 'Test processing file',
    },
  };

  const testDraftVersion: ApiDataSetDraftVersion = {
    id: 'draft-version-id',
    version: '2.0',
    status: 'Draft',
    type: 'Major',
    totalResults: 20_000,
    releaseVersion: {
      id: testDraftRelease.id,
      title: testDraftRelease.title,
    },
    file: {
      id: 'draft-file-id',
      title: 'Test draft file',
    },
    filters: ['Test draft filter'],
    geographicLevels: ['National', 'Local authority'],
    indicators: ['Test draft indicator'],
    timePeriods: {
      start: '2018',
      end: '2024',
    },
  };

  const testPatchDraftVersion: ApiDataSetDraftVersion = {
    ...testDraftVersion,
    version: '2.0.1',
    type: 'Patch',
  };

  const testMinorDraftVersion: ApiDataSetDraftVersion = {
    ...testDraftVersion,
    version: '1.1',
    type: 'Minor',
  };

  const testInitialDraftVersion: ApiDataSetDraftVersion = {
    ...testDraftVersion,
    version: '1.0',
    type: 'Major',
  };

  beforeEach(() => {
    // By default the mappings are unavailable, so the version
    // comparison lists the contents without any changes.
    apiDataSetVersionService.getLocationsMapping.mockRejectedValue(
      new Error('Mapping not found'),
    );
    apiDataSetVersionService.getFiltersMapping.mockRejectedValue(
      new Error('Mapping not found'),
    );
    apiDataSetVersionService.getIndicatorsMapping.mockRejectedValue(
      new Error('Mapping not found'),
    );
  });

  test('renders correctly with data set summary', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testProcessingVersion,
    });

    renderPage();

    const summary = within(await screen.findByTestId('data-set-summary'));

    expect(summary.getByTestId('Status')).toHaveTextContent('Published');
    expect(summary.getByTestId('Summary')).toHaveTextContent(
      'Data set summary',
    );
  });

  test('renders correctly with processing draft version only', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testProcessingVersion,
    });

    renderPage();

    expect(screen.queryByTestId('draft-version-tasks')).not.toBeInTheDocument();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Draft version details' }),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('draft-version-summary'));

    expect(summary.getByTestId('Version')).toHaveTextContent('v2.0');
    expect(summary.getByTestId('Status')).toHaveTextContent('Processing');

    expect(summary.queryByTestId('Time periods')).not.toBeInTheDocument();
    expect(summary.queryByTestId('Geographic levels')).not.toBeInTheDocument();
    expect(summary.queryByTestId('Indicators')).not.toBeInTheDocument();
    expect(summary.queryByTestId('Filters')).not.toBeInTheDocument();
    expect(summary.queryByTestId('Actions')).not.toBeInTheDocument();

    expect(
      screen.queryByTestId('live-version-summary'),
    ).not.toBeInTheDocument();
  });

  test('renders correctly with processed draft version only', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
    });

    renderPage();

    expect(screen.queryByTestId('draft-version-tasks')).not.toBeInTheDocument();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Draft version details' }),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('draft-version-summary'));

    expect(summary.getByTestId('Version')).toHaveTextContent('v2.0');
    expect(summary.getByTestId('Status')).toHaveTextContent('Ready');
    expect(summary.getByTestId('Time periods')).toHaveTextContent(
      '2018 to 2024',
    );
    expect(summary.getByTestId('Geographic levels')).toHaveTextContent(
      'National, Local authority',
    );
    expect(summary.getByTestId('Indicators')).toHaveTextContent(
      'Test draft indicator',
    );
    expect(summary.getByTestId('Filters')).toHaveTextContent(
      'Test draft filter',
    );
    expect(
      summary.getByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/changelog/draft-version-id',
    );
    expect(
      summary.getByRole('link', { name: 'Preview API data set' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview',
    );
    expect(
      summary.getByRole('link', { name: 'View preview token log' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview-tokens',
    );
    expect(
      summary.getByRole('button', { name: 'Remove draft version' }),
    ).toBeInTheDocument();

    // Latest live version sections not rendered

    expect(
      screen.queryByTestId('live-version-summary'),
    ).not.toBeInTheDocument();
  });

  test('renders warning when draft version file is not API compatible', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: { ...testDraftVersion, publicApiCompatible: false },
    });

    renderPage();

    expect(
      await screen.findByTestId('api-incompatible-warning'),
    ).toHaveTextContent('failed the API compatibility checks');

    expect(
      within(screen.getByTestId('draft-version-summary')).getByTestId(
        'API compatible',
      ),
    ).toHaveTextContent('No');
  });

  test('does not render warning when draft version file is API compatible', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: { ...testDraftVersion, publicApiCompatible: true },
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    expect(
      screen.queryByTestId('api-incompatible-warning'),
    ).not.toBeInTheDocument();
  });

  test('does not render warning when draft version file API compatibility is unknown', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: { ...testDraftVersion, publicApiCompatible: null },
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    expect(
      screen.queryByTestId('api-incompatible-warning'),
    ).not.toBeInTheDocument();

    expect(
      within(screen.getByTestId('draft-version-summary')).getByTestId(
        'API compatible',
      ),
    ).toHaveTextContent('Not available');
  });

  test('does not render the `Remove draft version` button for a user without permission to manage public API data sets', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
    });

    renderPage({ user: testAnalystUser });

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('draft-version-summary'));

    expect(
      summary.queryByRole('button', { name: 'Remove draft version' }),
    ).not.toBeInTheDocument();
  });

  test('renders correctly with latest live version only', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage();

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Live version details' }),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('live-version-summary'));

    expect(summary.getByTestId('Version')).toHaveTextContent('v1.1');
    expect(summary.getByTestId('Status')).toHaveTextContent('Published');
    expect(summary.getByTestId('Time periods')).toHaveTextContent(
      '2018 to 2023',
    );
    expect(summary.getByTestId('Indicators')).toHaveTextContent(
      'Test live indicator',
    );
    expect(summary.getByTestId('Filters')).toHaveTextContent(
      'Test live filter',
    );
    expect(
      summary.getByRole('link', { name: /View live data set/ }),
    ).toHaveAttribute(
      'href',
      'http://localhost/data-catalogue/data-set/live-file-id',
    );
    expect(
      summary.getByRole('link', { name: 'View changelog and guidance notes' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/changelog/live-version-id',
    );
    expect(
      summary.getByRole('link', { name: 'View version history' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/versions',
    );

    // Draft version sections not rendered

    expect(screen.queryByTestId('draft-version-tasks')).not.toBeInTheDocument();

    expect(
      screen.queryByRole('heading', { name: 'Draft version details' }),
    ).not.toBeInTheDocument();

    expect(
      screen.queryByTestId('draft-version-summary'),
    ).not.toBeInTheDocument();
  });

  test('renders correctly with draft and latest live version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        mappingStatus: {
          filtersComplete: false,
          locationsComplete: false,
          indicatorsComplete: false,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: false,
          isMajorVersionUpdate: false,
        },
      },
      latestLiveVersion: testLiveVersion,
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    // Tasks

    expect(
      screen.getByRole('heading', { name: 'Draft version tasks' }),
    ).toBeInTheDocument();
    expect(screen.getByTestId('draft-version-tasks-intro')).toHaveTextContent(
      'follow the action required under the draft version details (3 sections need action)',
    );

    const mapLocationsTask = within(screen.getByTestId('map-locations-task'));

    expect(
      mapLocationsTask.getByRole('link', { name: 'Map locations' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/locations-mapping',
    );
    expect(mapLocationsTask.getByText('Action required')).toBeInTheDocument();

    const mapFiltersTask = within(screen.getByTestId('map-filters-task'));

    expect(
      mapFiltersTask.getByRole('link', { name: 'Map filters' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/filters-mapping',
    );
    expect(mapFiltersTask.getByText('Action required')).toBeInTheDocument();

    // Live version is before the draft version.

    const comparison = screen.getByTestId('version-comparison');
    const columns = within(comparison).getAllByRole('heading', { level: 3 });

    expect(columns).toHaveLength(2);
    expect(columns[0]).toHaveTextContent('Live version details');
    expect(columns[1]).toHaveTextContent('Draft version details');

    // Draft version

    expect(
      screen.getByRole('heading', { name: 'Draft version details' }),
    ).toBeInTheDocument();

    const draftSummary = within(screen.getByTestId('draft-version-summary'));

    expect(draftSummary.getByTestId('Version')).toHaveTextContent('v2.0');
    expect(draftSummary.getByTestId('Status')).toHaveTextContent('Ready');
    expect(draftSummary.getByTestId('Time periods')).toHaveTextContent(
      'Minor update',
    );
    expect(draftSummary.getByTestId('Time periods')).toHaveTextContent(
      '2018 to 2024',
    );
    expect(draftSummary.getByTestId('map-locations-task')).toHaveTextContent(
      'National, Local authority',
    );
    expect(draftSummary.getByTestId('map-indicators-task')).toHaveTextContent(
      'Test draft indicator',
    );
    expect(draftSummary.getByTestId('map-filters-task')).toHaveTextContent(
      'Test draft filter',
    );
    expect(
      draftSummary.getByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/changelog/draft-version-id',
    );
    expect(
      draftSummary.getByRole('link', { name: 'Preview API data set' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview',
    );
    expect(
      draftSummary.getByRole('link', { name: 'View preview token log' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview-tokens',
    );
    expect(
      draftSummary.getByRole('button', { name: 'Remove draft version' }),
    ).toBeInTheDocument();

    // Latest live version

    expect(
      screen.getByRole('heading', { name: 'Live version details' }),
    ).toBeInTheDocument();

    const liveSummary = within(screen.getByTestId('live-version-summary'));

    expect(liveSummary.getByTestId('Version')).toHaveTextContent('v1.1');
    expect(liveSummary.getByTestId('Status')).toHaveTextContent('Published');
    expect(liveSummary.getByTestId('Time periods')).toHaveTextContent(
      '2018 to 2023',
    );
    expect(liveSummary.getByTestId('Geographic levels')).toHaveTextContent(
      'National, Local authority',
    );
    expect(liveSummary.getByTestId('Indicators')).toHaveTextContent(
      'Test live indicator',
    );
    expect(liveSummary.getByTestId('Filters')).toHaveTextContent(
      'Test live filter',
    );
    expect(
      liveSummary.getByRole('link', { name: /View live data set/ }),
    ).toHaveAttribute(
      'href',
      'http://localhost/data-catalogue/data-set/live-file-id',
    );
    expect(
      liveSummary.getByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/changelog/live-version-id',
    );
    expect(
      liveSummary.getByRole('link', { name: 'View version history' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/versions',
    );
  });

  test('renders the changes between the live and draft versions', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        geographicLevels: ['National'],
        mappingStatus: {
          filtersComplete: true,
          locationsComplete: true,
          indicatorsComplete: false,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: true,
          isMajorVersionUpdate: true,
        },
      },
      latestLiveVersion: testLiveVersion,
    });
    apiDataSetVersionService.getLocationsMapping.mockResolvedValue({
      levels: {
        national: {
          candidates: {
            England: { label: 'England', code: 'E92000001' },
          },
          mappings: {
            England: {
              candidateKey: 'England',
              publicId: 'england-public-id',
              source: { label: 'England', code: 'E92000001' },
              type: 'AutoMapped',
            },
          },
        },
        localAuthority: {
          candidates: {},
          mappings: {
            Sheffield: {
              publicId: 'sheffield-public-id',
              source: { label: 'Sheffield', code: 'E08000019' },
              type: 'AutoNone',
            },
          },
        },
      },
    });
    apiDataSetVersionService.getFiltersMapping.mockResolvedValue({
      candidates: {
        Sex: {
          label: 'Sex',
          options: {
            Boys: { label: 'Boys' },
            Girls: { label: 'Girls' },
            Total: { label: 'Total' },
          },
        },
      },
      mappings: {
        Sex: {
          publicId: 'sex-public-id',
          source: { label: 'Sex' },
          type: 'AutoMapped',
          candidateKey: 'Sex',
          optionMappings: {
            Boys: {
              candidateKey: 'Boys',
              publicId: 'boys-public-id',
              source: { label: 'Boys' },
              type: 'AutoMapped',
            },
            Female: {
              candidateKey: 'Girls',
              publicId: 'girls-public-id',
              source: { label: 'Female' },
              type: 'ManualMapped',
            },
          },
        },
      },
    });
    apiDataSetVersionService.getIndicatorsMapping.mockResolvedValue({
      candidates: {
        Enrolments: { label: 'Enrolments' },
        Absence: { label: 'Absence rate' },
      },
      mappings: {
        Enrolments: {
          candidateKey: 'Enrolments',
          publicId: 'enrolments-public-id',
          source: { label: 'Enrolments' },
          type: 'AutoMapped',
        },
        Exclusions: {
          publicId: 'exclusions-public-id',
          source: { label: 'Exclusions' },
          type: 'AutoNone',
        },
      },
    });

    renderPage();

    await waitFor(() => {
      expect(
        screen.getByTestId('draft-locations-no-mapping'),
      ).toBeInTheDocument();
    });

    expect(screen.getByTestId('draft-version-tasks-intro')).toHaveTextContent(
      '(1 section needs action)',
    );

    const draftSummary = within(screen.getByTestId('draft-version-summary'));

    // Locations - deleted level is a major change

    const locations = within(draftSummary.getByTestId('map-locations-task'));

    expect(
      locations.getByTestId('map-locations-task-status'),
    ).toHaveTextContent('Complete');
    expect(locations.getByTestId('locations-change-status')).toHaveTextContent(
      'Major update',
    );

    const noMappingLocations = within(
      locations.getByTestId('draft-locations-no-mapping'),
    );
    expect(
      noMappingLocations.getByRole('heading', {
        name: 'No mapping available (1)',
      }),
    ).toBeInTheDocument();
    expect(noMappingLocations.getByText('Major update')).toBeInTheDocument();
    expect(
      noMappingLocations.getByRole('button', { name: /Local Authority \(1\)/ }),
    ).toBeInTheDocument();

    expect(
      locations.getByRole('heading', { name: 'Unchanged locations (1)' }),
    ).toBeInTheDocument();

    // Filters - manually mapped and new options are minor changes

    const filters = within(draftSummary.getByTestId('map-filters-task'));

    expect(filters.getByTestId('map-filters-task-status')).toHaveTextContent(
      'Complete',
    );
    expect(filters.getByTestId('filters-change-status')).toHaveTextContent(
      'Minor update',
    );
    expect(
      filters.getByRole('heading', { name: 'Mapped filter options (1)' }),
    ).toBeInTheDocument();
    expect(
      filters.getByRole('heading', { name: 'New filter options (1)' }),
    ).toBeInTheDocument();
    expect(
      filters.getByRole('heading', { name: 'Unchanged filter options (1)' }),
    ).toBeInTheDocument();

    // Indicators - still needs mapping

    const indicators = within(draftSummary.getByTestId('map-indicators-task'));

    expect(
      indicators.getByTestId('map-indicators-task-status'),
    ).toHaveTextContent('Action required: 1 unmapped');
    expect(
      indicators.queryByTestId('indicators-change-status'),
    ).not.toBeInTheDocument();

    const blockHeadings = indicators
      .getAllByRole('heading', { level: 4 })
      .map(heading => heading.textContent);

    // Changes are listed before unchanged items.
    expect(blockHeadings).toEqual([
      'Unmapped indicators (1)',
      'New indicators (1)',
      'Unchanged indicators (1)',
    ]);

    expect(
      within(indicators.getByTestId('draft-indicators-unmapped')).getByText(
        'Exclusions',
      ),
    ).toBeInTheDocument();
    expect(
      within(indicators.getByTestId('draft-indicators-new')).getByText(
        'Absence rate',
      ),
    ).toBeInTheDocument();

    // Live version - changed items first, tagged

    const liveSummary = within(screen.getByTestId('live-version-summary'));
    const liveIndicators = liveSummary
      .getByTestId('Indicators')
      .querySelectorAll('li');

    expect(liveIndicators).toHaveLength(2);
    expect(liveIndicators[0]).toHaveTextContent('ExclusionsRemoved');
    expect(liveIndicators[1]).toHaveTextContent('Enrolments');
    expect(
      within(liveIndicators[1]).queryByText(/Removed|Mapped/),
    ).not.toBeInTheDocument();
  });

  test('doesnt render Remove Draft button if working with a PATCH draft version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testPatchDraftVersion,
        mappingStatus: {
          filtersComplete: false,
          locationsComplete: false,
          indicatorsComplete: false,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: false,
          isMajorVersionUpdate: false,
        },
      },
      latestLiveVersion: testLiveVersion,
    });

    renderPage();

    await waitFor(() => {
      expect(
        screen.queryByText('Remove draft version'),
      ).not.toBeInTheDocument();
    });
  });

  test('renders the correct draft version (v1) actions', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '1.0',
      },
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('draft-version-summary'));

    expect(
      summary.getByRole('link', { name: 'Preview API data set' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview',
    );
    expect(
      summary.getByRole('link', { name: 'View preview token log' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-2-id/api-data-sets/data-set-id/preview-tokens',
    );
    expect(
      summary.getByRole('button', { name: 'Remove draft version' }),
    ).toBeInTheDocument();
    expect(
      summary.queryByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not render the `Remove draft version` button when release cannot be updated', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
    });

    renderPage({
      releaseVersion: { ...testDraftRelease, approvalStatus: 'Approved' },
    });

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('draft-version-summary'));

    expect(
      summary.queryByRole('button', { name: 'Remove draft version' }),
    ).not.toBeInTheDocument();
  });

  test('renders correct latest live version (v1) actions', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: {
        ...testLiveVersion,
        version: '1.0',
      },
    });

    renderPage();

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'Live version details' }),
    ).toBeInTheDocument();

    const summary = within(screen.getByTestId('live-version-summary'));

    // Not rendered for v1
    expect(
      summary.queryByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).not.toBeInTheDocument();
    expect(
      summary.queryByRole('link', { name: 'View version history' }),
    ).not.toBeInTheDocument();
  });

  test('renders correct latest live version (non-v1) actions when release cannot be updated', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage({
      releaseVersion: { ...testDraftRelease, approvalStatus: 'Approved' },
    });

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    const summary = within(screen.getByTestId('live-version-summary'));

    expect(
      summary.getByRole('link', { name: /View live data set/ }),
    ).toHaveAttribute(
      'href',
      'http://localhost/data-catalogue/data-set/live-file-id',
    );
    expect(
      summary.getByRole('link', {
        name: 'View changelog and guidance notes',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/changelog/live-version-id',
    );
    expect(
      summary.getByRole('link', { name: 'View version history' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1-id/api-data-sets/data-set-id/versions',
    );
  });

  test('renders the `Create new version` button when release can be updated and no draft version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage();

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.getByRole('button', {
        name: 'Create a new version of this data set',
      }),
    ).toBeInTheDocument();
  });

  test('does not render the `Create new version` button for a user without permission to manage public API data sets', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage({ user: testAnalystUser });

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.queryByRole('button', {
        name: 'Create a new version of this data set',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not render the `Create new version` button when release cannot be updated', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage({
      releaseVersion: { ...testDraftRelease, approvalStatus: 'Approved' },
    });

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.queryByRole('button', {
        name: 'Create a new version of this data set',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not render the `Create new version` button when there is a draft version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
      latestLiveVersion: testLiveVersion,
    });

    renderPage();

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.queryByRole('button', {
        name: 'Create a new version of this data set',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not render the `Create new version` button when release series includes a previous version of this data set', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      latestLiveVersion: testLiveVersion,
    });

    renderPage({
      releaseVersion: {
        ...testDraftRelease,
        releaseId: testDataSet.previousReleaseIds[0],
      },
    });

    expect(await screen.findByText('Live version details')).toBeInTheDocument();

    expect(
      screen.queryByRole('button', {
        name: 'Create a new version of this data set',
      }),
    ).not.toBeInTheDocument();
  });

  describe('finalising', () => {
    beforeEach(() => {
      jest.useFakeTimers({ advanceTimers: true });
    });
    afterEach(() => {
      jest.useRealTimers();
    });

    test('shows the finalise banner when mapping is complete', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      renderPage();

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      const banner = within(screen.getByTestId('notificationBanner'));
      expect(
        banner.getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();
      expect(
        banner.getByText('Draft API data set version is ready to be finalised'),
      ).toBeInTheDocument();
      expect(
        banner.getByRole('button', { name: 'Finalise this data set version' }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('heading', { name: 'Draft version tasks' }),
      ).toBeInTheDocument();
    });

    test('does not show the finalise banner when mapping is complete for a user without permission to manage public API data sets', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      renderPage({ user: testAnalystUser });

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      expect(
        screen.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();
    });

    test('shows a message for a user without permission to manage public API data sets when the data set is ready to be finalised', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      renderPage({ user: testAnalystUser });

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      const banner = within(screen.getByTestId('notificationBanner'));
      expect(
        banner.getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();
      expect(
        banner.getByText('Draft API data set version is ready to be finalised'),
      ).toBeInTheDocument();
      expect(
        banner.getByText(/you do not have the required role to do this/),
      ).toBeInTheDocument();
      expect(
        banner.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();
    });

    test('shows a message for a user without permission to manage public API data sets when mapping actions are required', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          mappingStatus: {
            filtersComplete: false,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      renderPage({ user: testAnalystUser });

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      const banner = within(screen.getByTestId('notificationBanner'));
      expect(
        banner.getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();
      expect(
        banner.getByText('Draft API data set version requires action'),
      ).toBeInTheDocument();
      expect(
        banner.getByText(/you do not have the required role to resolve this/),
      ).toBeInTheDocument();
    });

    test('successfully finalised', async () => {
      apiDataSetService.getDataSet.mockResolvedValueOnce({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });
      apiDataSetService.getDataSet.mockResolvedValueOnce({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Draft',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      const { user } = renderPage();

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      expect(apiDataSetVersionService.completeVersion).not.toHaveBeenCalled();

      const banner = within(screen.getByTestId('notificationBanner'));
      expect(
        banner.getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();

      await user.click(
        banner.getByRole('button', { name: 'Finalise this data set version' }),
      );

      await waitFor(() => {
        expect(apiDataSetVersionService.completeVersion).toHaveBeenCalledTimes(
          1,
        );
        expect(apiDataSetVersionService.completeVersion).toHaveBeenCalledWith({
          allowMajorVersionUpdate: false,
          dataSetVersionId: 'draft-version-id',
        });
      });

      expect(
        banner.getByRole('heading', { name: 'Finalising' }),
      ).toBeInTheDocument();
      expect(
        banner.getByText('Finalising draft API data set version'),
      ).toBeInTheDocument();
      expect(
        banner.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();

      expect(
        screen.queryByRole('heading', { name: 'Draft version tasks' }),
      ).not.toBeInTheDocument();

      await act(async () => {
        jest.runOnlyPendingTimers();
      });

      await waitFor(() => {
        expect(
          banner.getByText(
            'Draft API data set version is ready to be published',
          ),
        ).toBeInTheDocument();
      });

      expect(
        banner.getByRole('heading', {
          name: 'Mappings finalised',
        }),
      ).toBeInTheDocument();

      expect(
        banner.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();

      expect(
        screen.getByRole('heading', { name: 'Draft version tasks' }),
      ).toBeInTheDocument();
    });

    test('finalising failed', async () => {
      apiDataSetService.getDataSet.mockResolvedValueOnce({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: null,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
        },
        latestLiveVersion: testLiveVersion,
      });
      apiDataSetService.getDataSet.mockResolvedValueOnce({
        ...testDataSet,
        draftVersion: {
          ...testDraftVersion,
          status: 'Failed',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
            isMajorVersionUpdate: null,
          },
        },
        latestLiveVersion: testLiveVersion,
      });

      const { user } = renderPage();

      expect(
        await screen.findByText('Draft version details'),
      ).toBeInTheDocument();

      expect(apiDataSetVersionService.completeVersion).not.toHaveBeenCalled();

      const banner = within(screen.getByTestId('notificationBanner'));
      expect(
        banner.getByRole('heading', { name: 'Action required' }),
      ).toBeInTheDocument();

      await user.click(
        banner.getByRole('button', { name: 'Finalise this data set version' }),
      );

      await waitFor(() => {
        expect(apiDataSetVersionService.completeVersion).toHaveBeenCalledTimes(
          1,
        );
        expect(apiDataSetVersionService.completeVersion).toHaveBeenCalledWith({
          allowMajorVersionUpdate: false,
          dataSetVersionId: 'draft-version-id',
        });
      });

      expect(
        banner.getByRole('heading', { name: 'Finalising' }),
      ).toBeInTheDocument();
      expect(
        banner.getByText('Finalising draft API data set version'),
      ).toBeInTheDocument();
      expect(
        banner.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();

      await act(async () => {
        jest.runOnlyPendingTimers();
      });

      await waitFor(() => {
        expect(banner.getByText('There is a problem')).toBeInTheDocument();
      });

      expect(
        banner.getByText('Data set version finalisation failed'),
      ).toBeInTheDocument();

      expect(
        screen.queryByRole('heading', { name: 'Draft version tasks' }),
      ).not.toBeInTheDocument();
    });
  });

  test('renders error summary for non-BAU user when draft version has a major version update', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        status: 'Mapping',
        version: '2.0.1',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: true,
          filtersComplete: true,
          indicatorsComplete: true,
          filtersHaveMajorChange: true,
          locationsHaveMajorChange: true,
          indicatorsHaveMajorChange: true,
        },
      },
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.queryByText(
          'This API data set can not be published because it has major changes that are not allowed.',
          {
            selector: 'h2',
          },
        ),
      ).toBeInTheDocument();

      expect(() =>
        screen.getByText('Draft API data set version is ready to be published'),
      ).toThrow('Unable to find an element');

      expect(() =>
        screen.getByText(
          'This API data set can not be published until mapping has been completed.',
        ),
      ).toThrow('Unable to find an element');
    });
  });

  test('renders incomplete mapping error summary when all mappings are incomplete', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '2.0.1',
        status: 'Mapping',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: false,
          filtersComplete: false,
          indicatorsComplete: false,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: false,
        },
      },
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.queryByText(
          'This API data set can not be published until mapping has been completed.',
          {
            selector: 'h2',
          },
        ),
      ).toBeInTheDocument();

      expect(() =>
        screen.getByText('Draft API data set version is ready to be published'),
      ).toThrow('Unable to find an element');

      expect(() =>
        screen.getByText(
          'This API data set can not be published because it has major changes that are not allowed.',
        ),
      ).toThrow('Unable to find an element');
    });
  });

  test.each([true, false])(
    'renders incomplete mapping error summary when only indicators are incomplete and indicatorsHaveMajorChange is %s',
    async indicatorsHaveMajorChange => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testPatchDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            isMajorVersionUpdate: true,
            locationsComplete: true,
            filtersComplete: true,
            indicatorsComplete: false,
            locationsHaveMajorChange: false,
            filtersHaveMajorChange: false,
            indicatorsHaveMajorChange,
          },
        },
      });

      renderPage({ user: testAnalystUser });

      expect(
        await screen.findByRole('heading', {
          level: 2,
          name: 'This API data set can not be published until mapping has been completed.',
        }),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('heading', {
          level: 2,
          name: 'This API data set can not be published because it has major changes that are not allowed.',
        }),
      ).not.toBeInTheDocument();
      expect(
        screen.getByText(
          'The data file uploaded has not been able to be fully auto mapped and as a result has incomplete location, filter or indicator manual mapping.',
        ),
      ).toBeInTheDocument();
      expect(
        within(screen.getByTestId('map-locations-task')).getByText('Complete'),
      ).toBeInTheDocument();
      expect(
        within(screen.getByTestId('map-filters-task')).getByText('Complete'),
      ).toBeInTheDocument();
      expect(
        within(screen.getByTestId('map-indicators-task')).getByText(
          'Incomplete',
        ),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();
    },
  );

  test('renders "Major Change" when user has selected a major change for the filters', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '2.0.1',
        status: 'Mapping',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: false,
          filtersComplete: true,
          indicatorsComplete: false,
          filtersHaveMajorChange: true,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: false,
        },
      },
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.queryByText(
          'This API data set can not be published until mapping has been completed.',
          {
            selector: 'h2',
          },
        ),
      ).toBeInTheDocument();

      expect(() =>
        screen.getByText('Draft API data set version is ready to be published'),
      ).toThrow('Unable to find an element');

      const mapLocationsTask = within(screen.getByTestId('map-locations-task'));
      const mapFiltersTask = within(screen.getByTestId('map-filters-task'));
      const mapIndicatorsTask = within(
        screen.getByTestId('map-indicators-task'),
      );

      expect(
        mapFiltersTask.queryByText('Major Change', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapLocationsTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapIndicatorsTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
    });
  });

  test('renders "Major Change" when user has selected a major change for the locations', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '2.0.1',
        status: 'Mapping',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: true,
          filtersComplete: false,
          indicatorsComplete: false,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: true,
          indicatorsHaveMajorChange: false,
        },
      },
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.queryByText(
          'This API data set can not be published until mapping has been completed.',
          {
            selector: 'h2',
          },
        ),
      ).toBeInTheDocument();

      expect(() =>
        screen.getByText('Draft API data set version is ready to be published'),
      ).toThrow('Unable to find an element');

      const mapLocationsTask = within(screen.getByTestId('map-locations-task'));
      const mapFiltersTask = within(screen.getByTestId('map-filters-task'));
      const mapIndicatorsTask = within(
        screen.getByTestId('map-indicators-task'),
      );

      expect(
        mapFiltersTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapLocationsTask.queryByText('Major Change', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapIndicatorsTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
    });
  });

  test('renders "Major Change" when user has selected a major change for the indicators', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '2.0.1',
        status: 'Mapping',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: false,
          filtersComplete: false,
          indicatorsComplete: true,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: true,
        },
      },
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.queryByText(
          'This API data set can not be published until mapping has been completed.',
          {
            selector: 'h2',
          },
        ),
      ).toBeInTheDocument();

      expect(() =>
        screen.getByText('Draft API data set version is ready to be published'),
      ).toThrow('Unable to find an element');

      const mapLocationsTask = within(screen.getByTestId('map-locations-task'));
      const mapFiltersTask = within(screen.getByTestId('map-filters-task'));
      const mapIndicatorsTask = within(
        screen.getByTestId('map-indicators-task'),
      );

      expect(
        mapFiltersTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapLocationsTask.queryByText('Incomplete', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
      expect(
        mapIndicatorsTask.queryByText('Major Change', {
          selector: 'strong',
        }),
      ).toBeInTheDocument();
    });
  });

  test('shows the finalise banner when patch mapping is complete without major changes', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testPatchDraftVersion,
        status: 'Mapping',
        mappingStatus: {
          isMajorVersionUpdate: false,
          locationsComplete: true,
          filtersComplete: true,
          indicatorsComplete: true,
          filtersHaveMajorChange: false,
          locationsHaveMajorChange: false,
          indicatorsHaveMajorChange: false,
        },
      },
    });

    renderPage();

    expect(
      await screen.findByText(
        'Draft API data set version is ready to be finalised',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('button', { name: 'Finalise this data set version' }),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', {
        level: 2,
        name: 'This API data set can not be published until mapping has been completed.',
      }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('heading', {
        level: 2,
        name: 'This API data set can not be published because it has major changes that are not allowed.',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not render error summary when draft version is not a patch version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        version: '2.0',
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: true,
          filtersComplete: true,
          indicatorsComplete: true,
          filtersHaveMajorChange: true,
          locationsHaveMajorChange: true,
          indicatorsHaveMajorChange: true,
        },
      },
    });

    renderPage();

    expect(
      await screen.findByTestId('draft-version-summary'),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', {
        level: 2,
        name: 'This API data set can not be published because it has major changes that are not allowed.',
      }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('heading', {
        level: 2,
        name: 'This API data set can not be published until mapping has been completed.',
      }),
    ).not.toBeInTheDocument();
  });

  test('renders cancel replacement link with correct releaseVersionId in replaceTabRoute when draftVersion.originalFileId is present', async () => {
    const testOriginalFileId = 'original-file-123';
    const testDraftVersionWithOriginalFileId = {
      ...testDraftVersion,
      status: 'Mapping' as const,
      originalFileId: testOriginalFileId,
      version: '2.0.1',
      mappingStatus: {
        isMajorVersionUpdate: true,
        locationsComplete: true,
        filtersComplete: true,
        indicatorsComplete: true,
        filtersHaveMajorChange: true,
        locationsHaveMajorChange: true,
        indicatorsHaveMajorChange: true,
      },
    };

    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersionWithOriginalFileId,
    });

    renderPage({ user: testAnalystUser });

    await waitFor(() => {
      expect(
        screen.getByText(
          /This API data set can not be published because it has major changes that are not allowed./,
        ),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('link', {
          name: 'cancel the ongoing replacement',
        }),
      ).toHaveAttribute(
        'href',
        `/publication/publication-1/release/${testDraftVersionWithOriginalFileId.releaseVersion.id}/data/${testOriginalFileId}/replace`,
      );
    });
  });

  test('does not render cancel replacement link when draftVersion.originalFileId is not present', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testDraftVersion,
        mappingStatus: {
          isMajorVersionUpdate: true,
          locationsComplete: true,
          filtersComplete: true,
          indicatorsComplete: true,
          filtersHaveMajorChange: true,
          locationsHaveMajorChange: true,
          indicatorsHaveMajorChange: true,
        },
        // no originalFileId
      },
    });

    renderPage();
    await waitFor(() => {
      expect(
        screen.queryByText('cancel the ongoing replacement'),
      ).not.toBeInTheDocument();
    });
  });

  test.each([
    ['patch', testPatchDraftVersion],
    ['minor', testMinorDraftVersion],
    ['major', testDraftVersion],
  ])('unfinalises a finalised %s version', async (_, draftVersion) => {
    apiDataSetService.getDataSet
      .mockResolvedValueOnce({
        ...testDataSet,
        draftVersion,
      })
      .mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...draftVersion,
          status: 'Mapping',
          mappingStatus: {
            filtersComplete: true,
            locationsComplete: true,
            indicatorsComplete: true,
            filtersHaveMajorChange: false,
            locationsHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
            isMajorVersionUpdate: false,
          },
        },
      });
    apiDataSetVersionService.unfinaliseVersion.mockResolvedValue();

    const { user } = renderPage();

    const finalisedDraftSummary = within(
      await screen.findByTestId('draft-version-summary'),
    );
    expect(finalisedDraftSummary.getByTestId('Status')).toHaveTextContent(
      'Ready',
    );

    await user.click(
      screen.getByRole('button', {
        name: 'Unfinalise this data set version',
      }),
    );

    const dialog = within(screen.getByRole('dialog'));
    expect(
      dialog.getByText(/return it to the mapping step/),
    ).toBeInTheDocument();

    await user.click(
      dialog.getByRole('button', { name: 'Unfinalise data set version' }),
    );

    await waitFor(() => {
      expect(apiDataSetVersionService.unfinaliseVersion).toHaveBeenCalledWith(
        draftVersion.id,
      );
      expect(screen.getByTestId('draft-version-tasks')).toBeInTheDocument();
      expect(
        within(screen.getByTestId('draft-version-summary')).getByTestId(
          'Status',
        ),
      ).toHaveTextContent('Action required');
      const draftVersionSummary = within(
        screen.getByTestId('draft-version-summary'),
      );
      expect(
        draftVersionSummary.getByTestId('Geographic levels'),
      ).toHaveTextContent('National, Local authority');
      expect(draftVersionSummary.getByTestId('Time periods')).toHaveTextContent(
        '2018 to 2024',
      );
      expect(draftVersionSummary.getByTestId('Indicators')).toHaveTextContent(
        'Test draft indicator',
      );
      expect(draftVersionSummary.getByTestId('Filters')).toHaveTextContent(
        'Test draft filter',
      );
      if (draftVersion.type !== 'Patch') {
        expect(
          draftVersionSummary.getByRole('button', {
            name: 'Remove draft version',
          }),
        ).toBeInTheDocument();
      }
      expect(
        screen.queryByRole('button', {
          name: 'Unfinalise this data set version',
        }),
      ).not.toBeInTheDocument();
      expect(
        screen.getByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('link', { name: 'Map locations' }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('link', { name: 'Map filters' }),
      ).toBeInTheDocument();
      expect(
        screen.getByRole('link', { name: 'Map indicators' }),
      ).toBeInTheDocument();
    });
  });

  test('does not show the unfinalise action for the initial version', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      status: 'Draft',
      draftVersion: testInitialDraftVersion,
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('button', {
        name: 'Unfinalise this data set version',
      }),
    ).not.toBeInTheDocument();
  });

  test('does not show the unfinalise action for an approved release', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: {
        ...testPatchDraftVersion,
      },
    });

    renderPage({
      releaseVersion: {
        ...testDraftRelease,
        approvalStatus: 'Approved',
      },
    });

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('button', {
        name: 'Unfinalise this data set version',
      }),
    ).not.toBeInTheDocument();
  });

  test('shows the unfinalise action for a user with permission to manage public API data sets', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
    });

    renderPage();

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('button', {
        name: 'Unfinalise this data set version',
      }),
    ).toBeInTheDocument();
  });

  test('does not show the unfinalise action for a user without permission to manage public API data sets', async () => {
    apiDataSetService.getDataSet.mockResolvedValue({
      ...testDataSet,
      draftVersion: testDraftVersion,
    });

    renderPage({ user: testAnalystUser });

    expect(
      await screen.findByText('Draft version details'),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('button', {
        name: 'Unfinalise this data set version',
      }),
    ).not.toBeInTheDocument();
  });

  describe('BAU override of major changes in a patch version', () => {
    const majorMappingStatus = {
      isMajorVersionUpdate: true,
      locationsComplete: true,
      filtersComplete: true,
      indicatorsComplete: true,
      filtersHaveMajorChange: true,
      locationsHaveMajorChange: false,
      indicatorsHaveMajorChange: false,
    };

    test('BAU user must acknowledge major changes before finalising', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testPatchDraftVersion,
          status: 'Mapping',
          mappingStatus: majorMappingStatus,
        },
      });

      const { user } = renderPage();

      expect(
        await screen.findByTestId('major-version-override-warning'),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('heading', {
          level: 2,
          name: 'This API data set can not be published because it has major changes that are not allowed.',
        }),
      ).not.toBeInTheDocument();

      const finaliseButton = screen.getByRole('button', {
        name: 'Finalise this data set version',
      });
      expect(finaliseButton).toBeDisabled();

      await user.click(
        screen.getByLabelText(
          'I understand this patch version contains major (breaking) changes',
        ),
      );
      expect(finaliseButton).toBeEnabled();

      await user.click(finaliseButton);

      await waitFor(() => {
        expect(apiDataSetVersionService.completeVersion).toHaveBeenCalledWith({
          dataSetVersionId: testPatchDraftVersion.id,
          allowMajorVersionUpdate: true,
        });
      });
    });

    test('BAU user sees incomplete mapping error summary and cannot override until mapping is complete', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testPatchDraftVersion,
          status: 'Mapping',
          mappingStatus: {
            ...majorMappingStatus,
            indicatorsComplete: false,
          },
        },
      });

      renderPage();

      expect(
        await screen.findByRole('heading', {
          level: 2,
          name: 'This API data set can not be published until mapping has been completed.',
        }),
      ).toBeInTheDocument();
      expect(
        screen.queryByTestId('major-version-override-warning'),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByLabelText(
          'I understand this patch version contains major (breaking) changes',
        ),
      ).not.toBeInTheDocument();
    });

    test('non-BAU user cannot override major changes', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testPatchDraftVersion,
          status: 'Mapping',
          mappingStatus: majorMappingStatus,
        },
      });

      renderPage({ user: testAnalystUser });

      expect(
        await screen.findByRole('heading', {
          level: 2,
          name: 'This API data set can not be published because it has major changes that are not allowed.',
        }),
      ).toBeInTheDocument();
      expect(
        screen.queryByTestId('major-version-override-warning'),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByLabelText(
          'I understand this patch version contains major (breaking) changes',
        ),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('button', {
          name: 'Finalise this data set version',
        }),
      ).not.toBeInTheDocument();
    });

    test('renders overridden warning when patch version with major changes has been finalised', async () => {
      apiDataSetService.getDataSet.mockResolvedValue({
        ...testDataSet,
        draftVersion: {
          ...testPatchDraftVersion,
          status: 'Draft',
          mappingStatus: majorMappingStatus,
        },
      });

      renderPage();

      expect(
        await screen.findByTestId('major-version-overridden-warning'),
      ).toBeInTheDocument();
      expect(
        screen.getByText('Draft API data set version is ready to be published'),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('heading', {
          level: 2,
          name: 'This API data set can not be published because it has major changes that are not allowed.',
        }),
      ).not.toBeInTheDocument();
    });
  });

  function renderPage(options?: {
    releaseVersion?: ReleaseVersion;
    dataSetId?: string;
    user?: User;
  }) {
    const {
      releaseVersion = testDraftRelease,
      dataSetId = 'data-set-id',
      user = testBauUser,
    } = options ?? {};

    const path = generatePath(releaseApiDataSetDetailsRoute.fullPath, {
      publicationId: releaseVersion.publicationId,
      releaseVersionId: releaseVersion.id,
      dataSetId,
    });

    return render(
      <TestRouterRenderer
        initialUrl={path}
        route={releaseApiDataSetDetailsRoute.fullPath}
      >
        <AuthContextTestProvider user={user}>
          <ReleaseVersionContextProvider releaseVersion={releaseVersion}>
            <ReleaseApiDataSetDetailsPage />
          </ReleaseVersionContextProvider>
        </AuthContextTestProvider>
      </TestRouterRenderer>,
    );
  }
});
