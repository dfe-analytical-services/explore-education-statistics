import { AuthContext } from '@admin/contexts/AuthContext';
import { TestConfigContextProvider } from '@admin/contexts/ConfigContext';
import DataFileReplacementPlan from '@admin/pages/release/data/components/DataFileReplacementPlan';
import _dataBlockService from '@admin/services/dataBlockService';
import _dataReplacementService, {
  DataReplacementPlan,
} from '@admin/services/dataReplacementService';
import _footnoteService from '@admin/services/footnoteService';
import _tableBuilderService, {
  PairedIndicators,
} from '@admin/services/tableBuilderService';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import render from '@common-test/render';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import noop from 'lodash/noop';
import React from 'react';
import { MemoryRouter } from 'react-router';

jest.mock('@admin/services/dataBlockService');
jest.mock('@admin/services/dataReplacementService');
jest.mock('@admin/services/footnoteService');
jest.mock('@admin/services/releaseDataFileService');
jest.mock('@admin/services/tableBuilderService');

const dataBlockService = _dataBlockService as jest.Mocked<
  typeof _dataBlockService
>;
const dataReplacementService = _dataReplacementService as jest.Mocked<
  typeof _dataReplacementService
>;
const tableBuilderService = _tableBuilderService as jest.Mocked<
  typeof _tableBuilderService
>;
const footnoteService = _footnoteService as jest.Mocked<
  typeof _footnoteService
>;

describe('DataReplacementPlan', () => {
  beforeEach(() => {
    tableBuilderService.getPairedIndicators.mockResolvedValue({
      pairedIndicators: [],
    });
  });

  const testReplacementPlan: DataReplacementPlan = {
    dataBlocks: [
      {
        id: 'block-1',
        name: 'Data block 1',
        filters: {
          'filter-1': {
            id: 'filter-1',
            label: 'Filter 1',
            valid: false,
            groups: {
              'group-1': {
                id: 'group-1',
                label: 'Group 1',
                valid: false,
                items: [
                  {
                    id: 'item-1',
                    label: 'Item 1',
                    valid: false,
                  },
                  {
                    id: 'item-2',
                    label: 'Item 2',
                    target: 'target-item-2',
                    valid: true,
                  },
                ],
              },
              'group-2': {
                id: 'group-2',
                label: 'Group 2',
                valid: true,
                items: [
                  {
                    id: 'item-3',
                    label: 'Item 3',
                    target: 'target-item-3',
                    valid: true,
                  },
                ],
              },
            },
          },
          'filter-2': {
            id: 'filter-2',
            label: 'Filter 2',
            target: 'target-filter-2',
            valid: false,
            groups: {
              'group-3': {
                id: 'group-3',
                label: 'Group 3',
                target: 'target-group-3',
                valid: true,
                items: [
                  {
                    id: 'item-4',
                    label: 'Item 4',
                    target: 'target-item-4',
                    valid: true,
                  },
                ],
              },
              'group-4': {
                id: 'group-4',
                label: 'Group 4',
                valid: false,
                items: [
                  {
                    id: 'item-5',
                    label: 'Item 5',
                    valid: false,
                  },
                  {
                    id: 'item-6',
                    label: 'Item 6',
                    valid: false,
                  },
                ],
              },
            },
          },
        },
        indicatorGroups: {
          'indicator-group-1': {
            id: 'indicator-group-1',
            label: 'Indicator group 1',
            valid: true,
            indicators: [
              {
                id: 'indicator-1',
                label: 'Indicator 1',
                name: 'indicator_1',
                target: 'target-indicator-1',
                valid: true,
              },
            ],
          },
          'indicator-group-2': {
            id: 'indicator-group-2',
            label: 'Indicator group 2',
            valid: false,
            indicators: [
              {
                id: 'indicator-2',
                label: 'Indicator 2',
                name: 'indicator_2',
                target: 'target-indicator-2',
                valid: true,
              },
              {
                id: 'indicator-3',
                label: 'Indicator 3',
                name: 'indicator_3',
                valid: false,
              },
            ],
          },
          'indicator-group-3': {
            id: 'indicator-group-3',
            label: 'Indicator group 3',
            valid: false,
            indicators: [
              {
                id: 'indicator-4',
                label: 'Indicator 4',
                name: 'indicator_4',
                target: 'target-indicator-4',
                valid: false,
              },
            ],
          },
        },
        locations: {
          Country: {
            label: 'Country',
            valid: true,
            locationAttributes: [
              {
                id: 'country-england',
                code: 'england',
                label: 'England',
                target: 'england',
                valid: true,
              },
            ],
          },
          LocalAuthority: {
            label: 'Local Authority',
            valid: false,
            locationAttributes: [
              {
                id: 'localAuthority-barnsley',
                code: 'barnsley',
                label: 'Barnsley',
                target: 'barnsley',
                valid: true,
              },
              {
                id: 'localAuthority-birmingham',
                code: 'birmingham',
                label: 'Birmingham',
                valid: false,
              },
            ],
          },
        },
        timePeriods: {
          start: { code: 'CY', year: 2016, label: '2016', valid: false },
          end: { code: 'CY', year: 2018, label: '2018', valid: true },
          valid: false,
        },
        valid: false,
      },
      {
        id: 'block-2',
        name: 'Data block 2',
        filters: {},
        indicatorGroups: {},
        locations: {},
        valid: true,
      },
    ],
    footnotes: [
      {
        id: 'footnote-1',
        content: 'Footnote 1',
        valid: false,
        filters: [
          {
            id: 'filter-3',
            label: 'Filter 3',
            valid: true,
          },
          {
            id: 'filter-4',
            label: 'Filter 4',
            valid: false,
          },
        ],
        filterGroups: [
          {
            id: 'group-1',
            label: 'Group 1',
            valid: true,
            filterId: 'filter-1',
            filterLabel: 'Filter 1',
          },
          {
            id: 'group-4',
            label: 'Group 4',
            valid: false,
            filterId: 'filter-2',
            filterLabel: 'Filter 2',
          },
        ],
        filterItems: [
          {
            id: 'item-1',
            label: 'Item 1',
            valid: false,
            filterId: 'filter-1',
            filterLabel: 'Filter 1',
            filterGroupId: 'group-2',
            filterGroupLabel: 'Group 2',
          },
          {
            id: 'item-2',
            label: 'Item 2',
            valid: true,
            filterId: 'filter-1',
            filterLabel: 'Filter 1',
            filterGroupId: 'group-3',
            filterGroupLabel: 'Group 3',
          },
          {
            id: 'item-3',
            label: 'Item 3',
            valid: false,
            filterId: 'filter-1',
            filterLabel: 'Filter 1',
            filterGroupId: 'group-2',
            filterGroupLabel: 'Group 2',
          },
          {
            id: 'item-4',
            label: 'Item 4',
            valid: false,
            filterId: 'filter-2',
            filterLabel: 'Filter 2',
            filterGroupId: 'group-5',
            filterGroupLabel: 'Group 5',
          },
        ],
        indicatorGroups: {
          'indicator-group-1': {
            id: 'indicator-group-1',
            label: 'Indicator group 1',
            valid: true,
            indicators: [
              {
                id: 'indicator-1',
                label: 'Indicator 1',
                name: 'indicator_1',
                target: 'target-indicator-1',
                valid: true,
              },
            ],
          },
          'indicator-group-2': {
            id: 'indicator-group-2',
            label: 'Indicator group 2',
            valid: false,
            indicators: [
              {
                id: 'indicator-3',
                label: 'Indicator 3',
                name: 'indicator_3',
                valid: false,
              },
            ],
          },
        },
      },
      {
        id: 'footnote-2',
        content: 'Footnote 2',
        valid: true,
        filters: [],
        filterGroups: [],
        filterItems: [],
        indicatorGroups: {},
      },
    ],
    apiDataSetVersionPlan: {
      id: 'version-1',
      dataSetId: 'data-set-1',
      name: 'Version 1',
      version: '1.0',
      status: 'Draft',
      mappingStatus: {
        locationsComplete: false,
        filtersComplete: false,
        indicatorsComplete: false,
        isMajorVersionUpdate: false,
        locationsHaveMajorChange: false,
        filtersHaveMajorChange: false,
        indicatorsHaveMajorChange: false,
      },
      readyToPublish: false,
      valid: false,
    },
    originalSubjectId: 'subject-1',
    replacementSubjectId: 'subject-2',
    valid: false,
    hasDataBlockAndReplacementHasAdditionalFilter: false,
    mapping: {
      indicators: { candidates: {}, mappings: {} },
      locations: { candidates: {}, mappings: {} },
      filters: { candidates: {}, mappings: {} },
    },
  };

  const testValidReplacementPlan: DataReplacementPlan = {
    dataBlocks: [
      {
        id: 'block-1',
        name: 'Data block 1',
        indicatorGroups: {},
        locations: {},
        filters: {},
        valid: true,
      },
      {
        id: 'block-2',
        name: 'Data block 2',
        indicatorGroups: {},
        locations: {},
        filters: {},
        valid: true,
      },
    ],
    footnotes: [
      {
        id: 'footnote-1',
        content: 'Footnote 1',
        indicatorGroups: {},
        filterItems: [],
        filterGroups: [],
        filters: [],
        valid: true,
      },
      {
        id: 'footnote-2',
        content: 'Footnote 2',
        indicatorGroups: {},
        filterItems: [],
        filterGroups: [],
        filters: [],
        valid: true,
      },
    ],
    originalSubjectId: 'subject-1',
    replacementSubjectId: 'subject-2',
    apiDataSetVersionPlan: {
      id: 'version-1',
      dataSetId: 'data-set-1',
      name: 'Version 1',
      version: '1.0',
      status: 'Draft',
      mappingStatus: {
        locationsComplete: true,
        filtersComplete: true,
        indicatorsComplete: true,
        isMajorVersionUpdate: false,
        locationsHaveMajorChange: false,
        filtersHaveMajorChange: false,
        indicatorsHaveMajorChange: false,
      },
      readyToPublish: true,
      valid: true,
    },
    valid: true,
    hasDataBlockAndReplacementHasAdditionalFilter: false,
    mapping: {
      indicators: { candidates: {}, mappings: {} },
      locations: { candidates: {}, mappings: {} },
      filters: { candidates: {}, mappings: {} },
    },
  };

  const locationsBauInstruction =
    /Please go to the API data sets tab and complete manual mapping process for locations\./;
  const filtersBauInstruction =
    /Please go to the API data sets tab and complete manual mapping process for filters\./;
  const indicatorsBauInstruction =
    /Please go to the API data sets tab and complete manual mapping process for indicators\./;
  const bauFinalisationMessage =
    /Please go to the API data sets tab and finalize the data set version mapping process\./;
  const standardUserInstruction =
    /You can view the Api data sets tab, but you do not have the required role to resolve the issue\. Please contact the explore education statistics team for support at explore\.statistics@education\.gov\.uk\./;

  test('renders the API errors section with links to API details page when a BAU user is viewing the page', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testReplacementPlan,
    );
    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
      true,
    );
    await waitFor(() => {
      const filtersHeading = screen.getByText('API data set filters: ERROR');
      const filtersParagraph = filtersHeading.closest('h3')?.nextElementSibling;
      const locationsHeading = screen.getByText(
        'API data set locations: ERROR',
      );
      const locationsParagraph =
        locationsHeading.closest('h3')?.nextElementSibling;
      const indicatorsHeading = screen.getByText(
        'API data set indicators: ERROR',
      );
      const indicatorsParagraph =
        indicatorsHeading.closest('h3')?.nextElementSibling;
      const finalizationHeading = screen.getByText(
        'API data set has to be finalized: ERROR',
      );
      const finalizationParagraph =
        finalizationHeading.closest('h3')?.nextElementSibling;

      expect(locationsHeading).toBeInTheDocument();
      expect(locationsParagraph).toBeInTheDocument();
      expect(locationsParagraph).toHaveTextContent(
        /Please go to the API data sets tab and complete manual mapping process for locations\./,
      );
      expect(
        within(locationsParagraph as HTMLElement).getByRole('link', {
          name: 'go to the API data sets tab',
          hidden: false,
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/data-set-1',
      );

      expect(filtersHeading).toBeInTheDocument();
      expect(filtersParagraph).toBeInTheDocument();
      expect(filtersParagraph).toHaveTextContent(
        /Please go to the API data sets tab and complete manual mapping process for filters\./,
      );
      expect(
        within(filtersParagraph as HTMLElement).getByRole('link', {
          name: 'go to the API data sets tab',
          hidden: false,
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/data-set-1',
      );

      expect(indicatorsHeading).toBeInTheDocument();
      expect(indicatorsParagraph).toBeInTheDocument();
      expect(indicatorsParagraph).toHaveTextContent(
        /Please go to the API data sets tab and complete manual mapping process for indicators\./,
      );
      expect(
        within(filtersParagraph as HTMLElement).getByRole('link', {
          name: 'go to the API data sets tab',
          hidden: false,
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/data-set-1',
      );

      expect(finalizationHeading).toBeInTheDocument();
      expect(finalizationParagraph).toBeInTheDocument();
      expect(finalizationParagraph).toHaveTextContent(bauFinalisationMessage);
      expect(
        within(finalizationParagraph as HTMLElement).getByRole('link', {
          name: 'go to the API data sets tab',
          hidden: false,
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/data-set-1',
      );
    });
  });

  it.each([true, false])(
    'renders the API errors section correctly when the filters are not complete but other mapping types are and bau user is %s',
    async bauUser => {
      dataReplacementService.getReplacementPlan.mockResolvedValue({
        ...testReplacementPlan,
        apiDataSetVersionPlan: {
          id: 'version-1',
          dataSetId: 'data-set-1',
          name: 'Version 1',
          version: '1.0',
          status: 'Draft',
          mappingStatus: {
            locationsComplete: true,
            filtersComplete: false,
            indicatorsComplete: true,
            isMajorVersionUpdate: true,
            locationsHaveMajorChange: false,
            filtersHaveMajorChange: true,
            indicatorsHaveMajorChange: false,
          },
          readyToPublish: false,
          valid: false,
        },
      });
      renderWithTestConfig(
        <MemoryRouter>
          <DataFileReplacementPlan
            cancelButton={<button type="button">Cancel</button>}
            publicationId="publication-1"
            releaseVersionId="release-1"
            fileId="file-1"
            replacementFileId="file-2"
          />
        </MemoryRouter>,
        bauUser,
      );
      await waitFor(() => {
        const filtersHeading = screen.getByText('API data set filters: ERROR');
        const filtersParagraph =
          filtersHeading.closest('h3')?.nextElementSibling;
        const locationsHeading = screen.getByText('API data set locations: OK');
        const locationsParagraph =
          locationsHeading.closest('h3')?.nextElementSibling;
        const indicatorsHeading = screen.getByText(
          'API data set indicators: OK',
        );
        const indicatorsParagraph =
          indicatorsHeading.closest('h3')?.nextElementSibling;
        const finalizationHeading = screen.getByText(
          'API data set has to be finalized: ERROR',
        );
        const finalizationParagraph =
          finalizationHeading.closest('h3')?.nextElementSibling;

        expect(locationsHeading).toBeInTheDocument();
        expect(locationsParagraph).toBeInTheDocument();
        expect(locationsParagraph).toHaveTextContent(
          /No manual mapping required for API data set locations\./,
        );

        expect(indicatorsHeading).toBeInTheDocument();
        expect(indicatorsParagraph).toBeInTheDocument();
        expect(indicatorsParagraph).toHaveTextContent(
          /No manual mapping required for API data set indicators\./,
        );

        expect(filtersHeading).toBeInTheDocument();
        expect(finalizationHeading).toBeInTheDocument();
        if (bauUser) {
          expect(filtersParagraph).toHaveTextContent(filtersBauInstruction);
          expect(finalizationParagraph).toHaveTextContent(
            bauFinalisationMessage,
          );
        } else {
          expect(filtersParagraph).toHaveTextContent(standardUserInstruction);
          expect(
            within(filtersParagraph as HTMLElement).getByRole('link', {
              name: 'view the Api data sets tab',
            }),
          ).toHaveAttribute(
            'href',
            '/publication/publication-1/release/release-1/api-data-sets/data-set-1',
          );
          expect(finalizationParagraph).toHaveTextContent(
            standardUserInstruction,
          );
        }
      });
    },
  );

  it.each([true, false])(
    'renders the API errors section correctly when the locations are not complete but other mapping types are and bau user is %s',
    async bauUser => {
      dataReplacementService.getReplacementPlan.mockResolvedValue({
        ...testReplacementPlan,
        apiDataSetVersionPlan: {
          id: 'version-1',
          dataSetId: 'data-set-1',
          name: 'Version 1',
          version: '1.0',
          status: 'Draft',
          mappingStatus: {
            locationsComplete: false,
            filtersComplete: true,
            indicatorsComplete: true,
            isMajorVersionUpdate: true,
            locationsHaveMajorChange: true,
            filtersHaveMajorChange: false,
            indicatorsHaveMajorChange: false,
          },
          readyToPublish: false,
          valid: false,
        },
      });
      renderWithTestConfig(
        <MemoryRouter>
          <DataFileReplacementPlan
            cancelButton={<button type="button">Cancel</button>}
            publicationId="publication-1"
            releaseVersionId="release-1"
            fileId="file-1"
            replacementFileId="file-2"
          />
        </MemoryRouter>,
        bauUser,
      );
      await waitFor(() => {
        const filtersHeading = screen.getByText('API data set filters: OK');
        const filtersParagraph =
          filtersHeading.closest('h3')?.nextElementSibling;
        const locationsHeading = screen.getByText(
          'API data set locations: ERROR',
        );
        const locationsParagraph =
          locationsHeading.closest('h3')?.nextElementSibling;
        const indicatorsHeading = screen.getByText(
          'API data set indicators: OK',
        );
        const indicatorsParagraph =
          indicatorsHeading.closest('h3')?.nextElementSibling;
        const finalizationHeading = screen.getByText(
          'API data set has to be finalized: ERROR',
        );
        const finalizationParagraph =
          finalizationHeading.closest('h3')?.nextElementSibling;

        expect(locationsHeading).toBeInTheDocument();
        expect(locationsParagraph).toBeInTheDocument();

        expect(filtersHeading).toBeInTheDocument();
        expect(filtersParagraph).toBeInTheDocument();
        expect(filtersParagraph).toHaveTextContent(
          /No manual mapping required for API data set filters\./,
        );

        expect(indicatorsHeading).toBeInTheDocument();
        expect(indicatorsParagraph).toBeInTheDocument();
        expect(indicatorsParagraph).toHaveTextContent(
          /No manual mapping required for API data set indicators\./,
        );

        expect(finalizationHeading).toBeInTheDocument();
        expect(finalizationParagraph).toBeInTheDocument();
        if (bauUser) {
          expect(locationsParagraph).toHaveTextContent(locationsBauInstruction);
          expect(finalizationParagraph).toHaveTextContent(
            bauFinalisationMessage,
          );
        } else {
          expect(locationsParagraph).toHaveTextContent(standardUserInstruction);
          expect(finalizationParagraph).toHaveTextContent(
            standardUserInstruction,
          );
        }
      });
    },
  );

  it.each([true, false])(
    'renders the API errors section correctly when the indicators are not complete but other mapping types are and bau user is %s',
    async bauUser => {
      dataReplacementService.getReplacementPlan.mockResolvedValue({
        ...testReplacementPlan,
        apiDataSetVersionPlan: {
          id: 'version-1',
          dataSetId: 'data-set-1',
          name: 'Version 1',
          version: '1.0',
          status: 'Draft',
          mappingStatus: {
            locationsComplete: true,
            filtersComplete: true,
            indicatorsComplete: false,
            isMajorVersionUpdate: true,
            locationsHaveMajorChange: false,
            filtersHaveMajorChange: false,
            indicatorsHaveMajorChange: true,
          },
          readyToPublish: false,
          valid: false,
        },
      });
      renderWithTestConfig(
        <MemoryRouter>
          <DataFileReplacementPlan
            cancelButton={<button type="button">Cancel</button>}
            publicationId="publication-1"
            releaseVersionId="release-1"
            fileId="file-1"
            replacementFileId="file-2"
          />
        </MemoryRouter>,
        bauUser,
      );
      await waitFor(() => {
        const filtersHeading = screen.getByText('API data set filters: OK');
        const filtersParagraph =
          filtersHeading.closest('h3')?.nextElementSibling;
        const locationsHeading = screen.getByText('API data set locations: OK');
        const locationsParagraph =
          locationsHeading.closest('h3')?.nextElementSibling;
        const indicatorsHeading = screen.getByText(
          'API data set indicators: ERROR',
        );
        const indicatorsParagraph =
          indicatorsHeading.closest('h3')?.nextElementSibling;
        const finalizationHeading = screen.getByText(
          'API data set has to be finalized: ERROR',
        );
        const finalizationParagraph =
          finalizationHeading.closest('h3')?.nextElementSibling;

        expect(locationsHeading).toBeInTheDocument();
        expect(locationsParagraph).toBeInTheDocument();

        expect(filtersHeading).toBeInTheDocument();
        expect(filtersParagraph).toBeInTheDocument();
        expect(filtersParagraph).toHaveTextContent(
          /No manual mapping required for API data set filters\./,
        );

        expect(locationsHeading).toBeInTheDocument();
        expect(locationsParagraph).toBeInTheDocument();
        expect(locationsParagraph).toHaveTextContent(
          /No manual mapping required for API data set locations\./,
        );

        expect(finalizationHeading).toBeInTheDocument();
        expect(finalizationParagraph).toBeInTheDocument();
        if (bauUser) {
          expect(indicatorsParagraph).toHaveTextContent(
            indicatorsBauInstruction,
          );
          expect(finalizationParagraph).toHaveTextContent(
            bauFinalisationMessage,
          );
        } else {
          expect(indicatorsParagraph).toHaveTextContent(
            standardUserInstruction,
          );
          expect(finalizationParagraph).toHaveTextContent(
            standardUserInstruction,
          );
        }
      });
    },
  );

  test('renders correctly with invalid plan', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: ERROR')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: ERROR')).toBeInTheDocument();
    });

    expect(
      screen.getByText(
        /One or more data blocks will be invalidated by this data replacement/,
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByText(
        /One or more footnotes will be invalidated by this data replacement/,
      ),
    ).toBeInTheDocument();

    const details = screen.getAllByRole('group');

    expect(details).toHaveLength(4);

    const dataBlock1 = within(details[0]);

    expect(
      dataBlock1.getByRole('button', { name: 'Data block 1 : ERROR' }),
    ).toBeInTheDocument();

    expect(dataBlock1.getByTestId('Country')).toHaveTextContent('England');
    expect(dataBlock1.getByTestId('Country')).not.toHaveTextContent(
      'England not present',
    );

    expect(dataBlock1.getByTestId('Local Authority')).toHaveTextContent(
      'Barnsley',
    );
    expect(dataBlock1.getByTestId('Local Authority')).not.toHaveTextContent(
      'Barnsley not present',
    );

    expect(dataBlock1.getByTestId('Local Authority')).toHaveTextContent(
      'Birmingham not present',
    );
    expect(dataBlock1.getByTestId('Start date')).toHaveTextContent(
      '2016 not present',
    );

    expect(dataBlock1.getByTestId('End date')).toHaveTextContent('2018');
    expect(dataBlock1.getByTestId('End date')).not.toHaveTextContent(
      '2018 not present',
    );

    expect(dataBlock1.getByTestId('Filter 1')).toHaveTextContent('Group 1');
    expect(dataBlock1.getByTestId('Filter 1')).toHaveTextContent('Group 2');

    expect(dataBlock1.getByTestId('Group 1')).toHaveTextContent(
      'Item 1 not present',
    );
    expect(dataBlock1.getByTestId('Group 1')).toHaveTextContent('Item 2');
    expect(dataBlock1.getByTestId('Group 1')).not.toHaveTextContent(
      'Item 2 not present',
    );

    expect(dataBlock1.getByTestId('Group 2')).toHaveTextContent('Item 3');
    expect(dataBlock1.getByTestId('Group 2')).not.toHaveTextContent(
      'Item 3 not present',
    );

    expect(dataBlock1.getByTestId('Filter 2')).toHaveTextContent('Group 3');
    expect(dataBlock1.getByTestId('Filter 2')).toHaveTextContent('Group 4');

    expect(dataBlock1.getByTestId('Group 3')).toHaveTextContent('Item 4');
    expect(dataBlock1.getByTestId('Group 3')).not.toHaveTextContent(
      'Item 4 not present',
    );

    expect(dataBlock1.getByTestId('Group 4')).toHaveTextContent(
      'Item 5 not present',
    );
    expect(dataBlock1.getByTestId('Group 4')).toHaveTextContent(
      'Item 6 not present',
    );

    expect(dataBlock1.getByTestId('Indicator group 1')).toHaveTextContent(
      'Indicator 1',
    );
    expect(dataBlock1.getByTestId('Indicator group 1')).not.toHaveTextContent(
      'Indicator 1 not present',
    );

    expect(dataBlock1.getByTestId('Indicator group 2')).toHaveTextContent(
      'Indicator 2',
    );
    expect(dataBlock1.getByTestId('Indicator group 2')).not.toHaveTextContent(
      'Indicator 2 not present',
    );
    expect(dataBlock1.getByTestId('Indicator group 2')).toHaveTextContent(
      'Indicator 3 not present',
    );

    expect(dataBlock1.getByTestId('Indicator group 3')).toHaveTextContent(
      'Indicator 4 not present',
    );

    expect(
      dataBlock1.getByRole('link', {
        name: 'Edit data block - Data block 1',
        hidden: true,
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-1?fromFileReplacementId=file-1',
    );
    expect(
      dataBlock1.getByRole('button', {
        name: 'Delete data block - Data block 1',
        hidden: true,
      }),
    ).toBeInTheDocument();

    const dataBlock2 = within(details[1]);

    expect(
      dataBlock2.getByRole('button', { name: /Data block 2/ }),
    ).toHaveTextContent('OK');

    expect(
      dataBlock2.getByText(
        'This data block has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    const footnote1 = within(details[2]);

    expect(
      footnote1.getByRole('button', { name: /Footnote 1/ }),
    ).toHaveTextContent('ERROR');

    expect(footnote1.getByTestId('Filter 1')).toHaveTextContent('Group 2');
    expect(footnote1.getByTestId('Filter 1')).toHaveTextContent('Group 3');
    expect(footnote1.getByTestId('Filter 1')).toHaveTextContent('Group 1');

    expect(footnote1.getByTestId('Group 2')).toHaveTextContent(
      'Item 1 not present',
    );
    expect(footnote1.getByTestId('Group 2')).toHaveTextContent(
      'Item 3 not present',
    );

    expect(footnote1.getByTestId('Group 3')).toHaveTextContent('Item 2');
    expect(footnote1.getByTestId('Group 3')).not.toHaveTextContent(
      'Item 2 not present',
    );

    expect(footnote1.getByTestId('Group 1')).toHaveTextContent(
      '(All selected)',
    );

    expect(footnote1.getByTestId('Filter 2')).toHaveTextContent('Group 5');
    expect(footnote1.getByTestId('Filter 2')).toHaveTextContent('Group 4');

    expect(footnote1.getByTestId('Group 5')).toHaveTextContent(
      'Item 4 not present',
    );
    expect(footnote1.getByTestId('Group 4')).toHaveTextContent(
      '(All selected)',
    );

    expect(footnote1.getByTestId('Filter 3')).toHaveTextContent(
      '(All selected)',
    );
    expect(footnote1.getByTestId('Filter 4')).toHaveTextContent(
      '(All selected)',
    );

    expect(footnote1.getByTestId('Indicator group 1')).toHaveTextContent(
      'Indicator 1',
    );
    expect(footnote1.getByTestId('Indicator group 1')).not.toHaveTextContent(
      'Indicator 1 not present',
    );
    expect(footnote1.getByTestId('Indicator group 2')).toHaveTextContent(
      'Indicator 3 not present',
    );

    const footnote2 = within(details[3]);

    expect(
      footnote2.getByRole('button', { name: /Footnote 2/ }),
    ).toHaveTextContent('OK');

    expect(
      footnote2.getByText(
        'This footnote has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole('button', { name: 'Confirm data replacement' }),
    ).not.toBeInTheDocument();
  });

  test('renders correctly with valid plan', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
      true,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: OK')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: OK')).toBeInTheDocument();
    });

    expect(
      screen.getByText(
        'All existing data blocks can be replaced by this data replacement.',
      ),
    ).toBeInTheDocument();
    expect(
      screen.getByText(
        'All existing footnotes can be replaced by this data replacement.',
      ),
    ).toBeInTheDocument();

    const details = screen.getAllByRole('group');

    expect(details).toHaveLength(4);

    const dataBlock1 = within(details[0]);

    expect(dataBlock1.getByText(/Data block 1/)).toBeInTheDocument();
    expect(dataBlock1.getByText('OK')).toBeInTheDocument();
    expect(
      dataBlock1.getByText(
        'This data block has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    const dataBlock2 = within(details[1]);

    expect(dataBlock2.getByText(/Data block 2/)).toBeInTheDocument();
    expect(dataBlock2.getByText('OK')).toBeInTheDocument();
    expect(
      dataBlock2.getByText(
        'This data block has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    const footnote1 = within(details[2]);

    expect(footnote1.getByText(/Footnote 1/)).toBeInTheDocument();
    expect(footnote1.getByText('OK')).toBeInTheDocument();
    expect(
      footnote1.getByText(
        'This footnote has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    const footnote2 = within(details[3]);

    expect(footnote2.getByText(/Footnote 2/)).toBeInTheDocument();
    expect(footnote2.getByText('OK')).toBeInTheDocument();
    expect(
      footnote2.getByText(
        'This footnote has no conflicts and can be replaced.',
      ),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('button', { name: 'Confirm data replacement' }),
    ).toBeInTheDocument();
  });

  test('renders correctly with notice when replacement data contains more filter columns than original data', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testValidReplacementPlan,
      hasDataBlockAndReplacementHasAdditionalFilter: true,
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: ERROR')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: OK')).toBeInTheDocument();
    });

    expect(
      screen.getByText(
        /The replacement data file has more filter columns than the original file and so can not be mapped. To complete the data replacement, reupload a replacement without the additional filter or remove all data blocks associated with the original data set./,
      ),
    ).toBeInTheDocument();
  });

  test('renders confirm button when user is not bau and replacement is linked to an API', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
      false,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: OK')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: OK')).toBeInTheDocument();
    });

    expect(screen.getByText('Confirm data replacement')).toBeInTheDocument();
  });

  test('renders confirm button when user is bau and replacement is linked to an API', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
      true,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: OK')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: OK')).toBeInTheDocument();
    });

    expect(screen.queryByText('Confirm data replacement')).toBeInTheDocument();
  });

  test('renders overridden warning and confirm button when patch version with major changes has been finalised by BAU', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testValidReplacementPlan,
      apiDataSetVersionPlan: {
        ...testValidReplacementPlan.apiDataSetVersionPlan!,
        version: '1.0.1',
        mappingStatus: {
          locationsComplete: true,
          filtersComplete: true,
          indicatorsComplete: true,
          isMajorVersionUpdate: true,
          locationsHaveMajorChange: false,
          filtersHaveMajorChange: true,
          indicatorsHaveMajorChange: false,
        },
      },
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: OK')).toBeInTheDocument();
    });

    expect(screen.getByText('API data set filters: OK')).toBeInTheDocument();
    expect(
      screen.getByTestId('major-version-overridden-warning'),
    ).toBeInTheDocument();
    expect(screen.getByText('Confirm data replacement')).toBeInTheDocument();
  });

  test('renders correctly with valid empty plan', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testValidReplacementPlan,
      dataBlocks: [],
      footnotes: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
      true,
    );

    await waitFor(() => {
      expect(screen.getByText('Data blocks: OK')).toBeInTheDocument();
      expect(screen.getByText('Footnotes: OK')).toBeInTheDocument();
    });

    expect(screen.getByText('No data blocks to replace.')).toBeInTheDocument();
    expect(screen.getByText('No footnotes to replace.')).toBeInTheDocument();
    expect(
      await screen.findByText(
        'No indicators have been paired for this data set.',
      ),
    ).toBeInTheDocument();
    expect(tableBuilderService.getPairedIndicators).toHaveBeenCalledWith(
      'release-1',
      'subject-1',
    );

    expect(screen.queryAllByRole('group')).toHaveLength(0);

    expect(
      screen.getByRole('button', { name: 'Confirm data replacement' }),
    ).toBeInTheDocument();
  });

  test('confirming the replacement passes on the maintained and dropped paired indicators', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testValidReplacementPlan,
      dataBlocks: [],
      footnotes: [],
      mapping: {
        ...testValidReplacementPlan.mapping,
        indicators: {
          candidates: {},
          mappings: {
            'indicator-1': {
              source: { id: 'indicator-1', label: 'Indicator 1', name: 'i1' },
              type: 'AutoSet',
              candidateKey: 'new-indicator-1',
            },
            'indicator-2': {
              source: { id: 'indicator-2', label: 'Indicator 2', name: 'i2' },
              type: 'AutoSet',
              candidateKey: 'new-indicator-2',
            },
            'indicator-3': {
              source: { id: 'indicator-3', label: 'Indicator 3', name: 'i3' },
              type: 'Unset',
            },
          },
        },
      },
    });
    tableBuilderService.getPairedIndicators.mockResolvedValue({
      pairedIndicators: [
        { parentIndicatorId: 'indicator-1', childIndicatorId: 'indicator-2' },
        { parentIndicatorId: 'indicator-2', childIndicatorId: 'indicator-3' },
      ],
    });
    dataReplacementService.replaceData.mockResolvedValue();

    const handleReplacement = jest.fn();

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
          onReplacement={handleReplacement}
        />
      </MemoryRouter>,
      true,
    );

    expect(await screen.findByText('Dropped')).toBeInTheDocument();

    await userEvent.click(
      screen.getByRole('button', { name: 'Confirm data replacement' }),
    );

    await waitFor(() => {
      expect(handleReplacement).toHaveBeenCalledWith({
        replacementSubjectId: testValidReplacementPlan.replacementSubjectId,
        pairedIndicators: [
          {
            parentIndicatorId: 'indicator-1',
            parentLabel: 'Indicator 1',
            childIndicatorId: 'indicator-2',
            childLabel: 'Indicator 2',
            maintained: true,
          },
          {
            parentIndicatorId: 'indicator-2',
            parentLabel: 'Indicator 2',
            childIndicatorId: 'indicator-3',
            childLabel: 'Indicator 3',
            maintained: false,
          },
        ],
      });
    });
  });

  test('cannot confirm the replacement until the paired indicators have loaded', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testValidReplacementPlan,
      dataBlocks: [],
      footnotes: [],
      mapping: {
        ...testValidReplacementPlan.mapping,
        indicators: {
          candidates: {},
          mappings: {
            'indicator-1': {
              source: { id: 'indicator-1', label: 'Indicator 1', name: 'i1' },
              type: 'AutoSet',
              candidateKey: 'new-indicator-1',
            },
            'indicator-2': {
              source: { id: 'indicator-2', label: 'Indicator 2', name: 'i2' },
              type: 'Unset',
            },
          },
        },
      },
    });

    let resolvePairedIndicators: (value: PairedIndicators) => void = noop;
    tableBuilderService.getPairedIndicators.mockReturnValue(
      new Promise(resolve => {
        resolvePairedIndicators = resolve;
      }),
    );
    dataReplacementService.replaceData.mockResolvedValue();

    const handleReplacement = jest.fn();

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
          onReplacement={handleReplacement}
        />
      </MemoryRouter>,
      true,
    );

    const confirmButton = await screen.findByRole('button', {
      name: 'Confirm data replacement',
    });
    expect(confirmButton).toBeAriaDisabled();

    await userEvent.click(confirmButton);

    expect(dataReplacementService.replaceData).not.toHaveBeenCalled();
    expect(handleReplacement).not.toHaveBeenCalled();

    resolvePairedIndicators({
      pairedIndicators: [
        { parentIndicatorId: 'indicator-1', childIndicatorId: 'indicator-2' },
      ],
    });

    await waitFor(() => {
      expect(confirmButton).not.toBeAriaDisabled();
    });

    await userEvent.click(confirmButton);

    await waitFor(() => {
      expect(handleReplacement).toHaveBeenCalledWith({
        replacementSubjectId: testValidReplacementPlan.replacementSubjectId,
        pairedIndicators: [
          {
            parentIndicatorId: 'indicator-1',
            parentLabel: 'Indicator 1',
            childIndicatorId: 'indicator-2',
            childLabel: 'Indicator 2',
            maintained: false,
          },
        ],
      });
    });
  });

  test('renders error message if there is an error loading replacement plan', async () => {
    dataReplacementService.getReplacementPlan.mockRejectedValue(
      new Error('Something went wrong'),
    );

    renderWithTestConfig(
      <DataFileReplacementPlan
        cancelButton={<button type="button">Cancel</button>}
        publicationId="publication-1"
        releaseVersionId="release-1"
        fileId="file-1"
        replacementFileId="file-2"
      />,
    );

    await waitFor(() => {
      expect(
        screen.getByText(
          'There was a problem loading the data replacement information.',
        ),
      ).toBeInTheDocument();
    });
  });

  test("renders correct 'Edit data block' link", async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      footnotes: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    expect(
      await screen.findByRole('button', { name: 'Data block 1 : ERROR' }),
    ).toBeInTheDocument();

    await userEvent.click(
      screen.getByRole('button', { name: /Data block 1 : ERROR/ }),
    );

    expect(
      screen.getByRole('link', { name: 'Edit data block - Data block 1' }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks/block-1?fromFileReplacementId=file-1',
    );
  });

  test("clicking 'Delete data block' button renders confirmation modal", async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      footnotes: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Data blocks: ERROR/)).toBeInTheDocument();
    });

    await userEvent.click(screen.getByText(/Data blocks: ERROR/));
    await userEvent.click(
      screen.getByRole('button', { name: 'Delete data block - Data block 1' }),
    );

    await waitFor(() => {
      expect(
        screen.getByText(/Are you sure you want to delete/),
      ).toBeInTheDocument();
    });

    const modal = within(screen.getByRole('dialog'));

    expect(modal.getByRole('heading')).toHaveTextContent('Delete data block');
    expect(
      modal.getByText(/Are you sure you want to delete/),
    ).toHaveTextContent("Are you sure you want to delete 'Data block 1'");
  });

  test('deleting data block hides modal and reloads replacement plan', async () => {
    dataBlockService.deleteDataBlock.mockResolvedValue(undefined);
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      footnotes: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Data blocks: ERROR/)).toBeInTheDocument();
    });

    await userEvent.click(screen.getByText(/Data blocks: ERROR/));
    await userEvent.click(
      screen.getByRole('button', { name: 'Delete data block - Data block 1' }),
    );

    await waitFor(() => {
      expect(
        screen.getByText(/Are you sure you want to delete/),
      ).toBeInTheDocument();
    });

    expect(screen.getByRole('dialog')).toBeInTheDocument();

    expect(dataBlockService.deleteDataBlock).not.toHaveBeenCalled();

    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      dataBlocks: [testReplacementPlan.dataBlocks[1]],
      footnotes: [],
    });

    await userEvent.click(screen.getByRole('button', { name: 'Confirm' }));

    await waitFor(() =>
      expect(
        screen.queryByText(/Are you sure you want to delete/),
      ).not.toBeInTheDocument(),
    );

    expect(dataBlockService.deleteDataBlock).toHaveBeenCalledTimes(1);
    expect(dataReplacementService.getReplacementPlan).toHaveBeenCalledTimes(2);

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

    const details = screen.getAllByRole('group');

    expect(details).toHaveLength(1);

    const dataBlock = within(details[0]);

    expect(
      dataBlock.getByRole('button', { name: /Data block 2/ }),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole('button', { name: /Data block 1/ }),
    ).not.toBeInTheDocument();
  });

  test("renders correct 'Edit footnote' link", async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      dataBlocks: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Footnote 1/)).toBeInTheDocument();
    });

    expect(
      screen.getByRole('button', { name: /Footnote 1/ }),
    ).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: /Footnote 1/ }));
    expect(screen.getByRole('link', { name: 'Edit footnote' })).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/footnotes/footnote-1',
    );
  });

  test("clicking 'Delete footnote' button renders confirmation modal", async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      dataBlocks: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Footnote 1/)).toBeInTheDocument();
    });

    expect(
      screen.getByRole('button', { name: /Footnote 1/ }),
    ).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: /Footnote 1/ }));
    await userEvent.click(
      screen.getByRole('button', { name: 'Delete footnote' }),
    );

    await waitFor(() => {
      expect(
        screen.getByText(
          'Are you sure you want to delete the following footnote?',
        ),
      ).toBeInTheDocument();
    });

    expect(screen.getByRole('dialog')).toBeInTheDocument();

    const modal = within(screen.getByRole('dialog'));

    expect(modal.getByRole('heading')).toHaveTextContent('Delete footnote');
    expect(
      modal.getByText(
        'Are you sure you want to delete the following footnote?',
      ),
    ).toBeInTheDocument();
    expect(modal.getByText('Footnote 1')).toBeInTheDocument();
  });

  test('deleting footnote hides modal and reloads replacement plan', async () => {
    footnoteService.deleteFootnote.mockResolvedValue(undefined);
    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      dataBlocks: [],
    });

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-1"
          releaseVersionId="release-1"
          fileId="file-1"
          replacementFileId="file-2"
        />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Footnote 1/)).toBeInTheDocument();
    });

    expect(dataReplacementService.getReplacementPlan).toHaveBeenCalledTimes(1);

    expect(
      screen.getByRole('button', { name: /Footnote 1/ }),
    ).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: /Footnote 1/ }));
    await userEvent.click(
      screen.getByRole('button', { name: 'Delete footnote' }),
    );

    expect(
      await screen.findByText(
        'Are you sure you want to delete the following footnote?',
      ),
    ).toBeInTheDocument();

    expect(screen.getByRole('dialog')).toBeInTheDocument();

    expect(footnoteService.deleteFootnote).not.toHaveBeenCalled();

    dataReplacementService.getReplacementPlan.mockResolvedValue({
      ...testReplacementPlan,
      dataBlocks: [],
      footnotes: [testReplacementPlan.footnotes[1]],
    });

    await userEvent.click(screen.getByRole('button', { name: 'Confirm' }));

    await waitFor(() =>
      expect(
        screen.queryByText(
          'Are you sure you want to delete the following footnote?',
        ),
      ).not.toBeInTheDocument(),
    );

    expect(footnoteService.deleteFootnote).toHaveBeenCalledTimes(1);
    expect(dataReplacementService.getReplacementPlan).toHaveBeenCalledTimes(2);

    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

    const details = screen.getAllByRole('group');

    expect(details).toHaveLength(1);

    const footnote = within(details[0]);

    expect(
      footnote.getByRole('button', { name: /Footnote 2/ }),
    ).toBeInTheDocument();

    expect(
      screen.queryByRole('button', { name: /Footnote 1/ }),
    ).not.toBeInTheDocument();
  });

  test('calls service to replace data when confirming replacement', async () => {
    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <DataFileReplacementPlan
          cancelButton={<button type="button">Cancel</button>}
          publicationId="publication-id"
          releaseVersionId="release-id"
          fileId="original-file-id"
          replacementFileId="replacement-file-id"
        />
      </MemoryRouter>,
      true,
    );

    await waitFor(() => {
      expect(screen.getByText('Confirm data replacement')).toBeInTheDocument();
    });

    expect(
      screen.getByRole('button', { name: 'Confirm data replacement' }),
    ).toBeInTheDocument();

    expect(dataReplacementService.replaceData).not.toHaveBeenCalled();

    await userEvent.click(
      screen.getByRole('button', { name: 'Confirm data replacement' }),
    );

    expect(dataReplacementService.replaceData).toHaveBeenCalledWith(
      'release-id',
      ['original-file-id'],
    );
  });

  function renderWithTestConfig(
    children: React.ReactNode,
    bauUser: boolean = false,
  ) {
    const defaultTestConfig = {
      appInsightsKey: '',
      publicAppUrl: 'http://localhost',
      publicApiUrl: 'http://public-api',
      publicApiDocsUrl: 'http://public-api-docs',
      enableReleaseRollover: false,
      tenant: 'ees',
      permittedEmbedUrlDomains: [
        'https://department-for-education.shinyapps.io',
      ],
      oidc: {
        clientId: '',
        authority: '',
        knownAuthorities: [''],
        adminApiScope: '',
        authorityMetadata: {
          authorizationEndpoint: '',
          tokenEndpoint: '',
          issuer: '',
          userInfoEndpoint: '',
          endSessionEndpoint: '',
        },
      },
    };
    const defaultPermissions = {
      isBauUser: bauUser,
      canAccessSystem: true,
      canAccessAnalystPages: true,
      canAccessAllImports: true,
      canManageAllTaxonomy: true,
      canManagePublicApiDataSets: true,
      isApprover: true,
    };

    const user = {
      id: 'user-1',
      name: 'Test User',
      permissions: defaultPermissions,
    };

    const createTestQueryClient = () => {
      return new QueryClient({
        defaultOptions: {
          queries: {
            // Avoid retries to speed up testing feedback
            retry: false,
          },
        },
      });
    };

    const testQueryClient = createTestQueryClient();

    return render(
      <TestConfigContextProvider
        config={{
          ...defaultTestConfig,
        }}
      >
        <QueryClientProvider client={testQueryClient}>
          <AuthContext value={{ user, status: 'authenticated' }}>
            {children}
          </AuthContext>
        </QueryClientProvider>
      </TestConfigContextProvider>,
    );
  }
});
