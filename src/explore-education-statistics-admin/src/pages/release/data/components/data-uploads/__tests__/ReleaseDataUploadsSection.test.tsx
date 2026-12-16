import ReleaseDataUploadsSection from '@admin/pages/release/data/components/data-uploads/ReleaseDataUploadsSection';
import _apiDataSetService, {
  ApiDataSetSummary,
  DataSetDraftVersionStatus,
} from '@admin/services/apiDataSetService';
import _releaseDataFileService, {
  DataFileImportStatus,
  DataFile,
  UploadDataFilesRequest,
  UploadZipDataFileRequest,
  ReplacementDataFile,
  DataSetUpload,
} from '@admin/services/releaseDataFileService';
import _dataReplacementService, {
  DataReplacementPlan,
} from '@admin/services/dataReplacementService';
import { act, screen, waitFor, within } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';
import _permissionService, {
  DataFilePermissions,
} from '@admin/services/permissionService';
import render from '@common-test/render';
import { TestConfigContextProvider } from '@admin/contexts/ConfigContext';
import { AuthContextTestProvider, User } from '@admin/contexts/AuthContext';
import { GlobalPermissions } from '@admin/services/authService';
import { ReleaseVersionContextProvider } from '@admin/pages/release/contexts/ReleaseVersionContext';
import { testRelease } from '@admin/pages/release/__data__/testRelease';
import _releaseVersionService, {
  ReleaseVersion,
} from '@admin/services/releaseVersionService';
import userEvent from '@testing-library/user-event';

jest.mock('@admin/services/releaseDataFileService');
jest.mock('@admin/services/permissionService');
jest.mock('@admin/services/dataReplacementService');
jest.mock('@admin/services/apiDataSetService');
jest.mock('@admin/services/releaseVersionService');

const releaseDataFileService = jest.mocked(_releaseDataFileService);
const permissionService = jest.mocked(_permissionService);
const dataReplacementService = jest.mocked(_dataReplacementService);
const apiDataSetService = jest.mocked(_apiDataSetService);
const releaseVersionService = jest.mocked(_releaseVersionService);

describe('ReleaseDataUploadsSection', () => {
  beforeEach(() => {
    document.body.className = 'govuk-frontend-supported';
  });

  const testBauUser: User = {
    id: 'user-id-1',
    name: 'BAU user',
    permissions: {
      isBauUser: true,
      canManagePublicApiDataSets: true,
    } as GlobalPermissions,
  };

  const testAnalystUser: User = {
    id: 'user-id-2',
    name: 'Analyst user',
    permissions: {
      isBauUser: false,
      canManagePublicApiDataSets: false,
    } as GlobalPermissions,
  };

  const testDataFiles: DataFile[] = [
    {
      id: 'data-1',
      title: 'Test data 1',
      userName: 'user1@test.com',
      fileName: 'data-1.csv',
      metaFileId: 'data-1-meta',
      metaFileName: 'data-1.meta.csv',
      rows: 100,
      fileSize: {
        size: 50,
        unit: 'Kb',
      },
      created: '2020-06-12T12:00:00',
      status: 'COMPLETE',
      replacementInProgress: false,
      permissions: {
        canCancelImport: false,
      },
    },
    {
      id: 'data-2',
      title: 'Test data 2',
      userName: 'user2@test.com',
      fileName: 'data-2.csv',
      metaFileId: 'data-2-meta',
      metaFileName: 'data-2.meta.csv',
      rows: 200,
      fileSize: {
        size: 100,
        unit: 'Kb',
      },
      created: '2020-07-01T12:00:00',
      status: 'COMPLETE',
      replacementInProgress: false,
      permissions: {
        canCancelImport: false,
      },
    },
  ];

  const testImportedDataFile: DataFile = {
    id: 'file-1',
    title: 'Test title',
    userName: 'user1@test.com',
    fileName: 'test-data.csv',
    metaFileId: 'file-1-meta',
    metaFileName: 'test-data.meta.csv',
    rows: undefined,
    fileSize: {
      size: 150,
      unit: 'Kb',
    },
    created: '2020-08-18T12:00:00',
    status: 'QUEUED',
    replacementInProgress: false,
    permissions: {
      canCancelImport: true,
    },
  };

  const testDataSetUpload: DataSetUpload = {
    id: 'upload-1',
    dataSetTitle: 'Test data set upload 1',
    dataFileName: 'data1.csv',
    dataFileSize: '200 B',
    metaFileName: 'meta1.csv',
    metaFileSize: '100 B',
    screeningStatus: 'PendingReview',
    created: new Date(),
    uploadedBy: 'test@test.com',
  };

  const testQueuedImportStatus: DataFileImportStatus = {
    status: 'QUEUED',
    percentageComplete: 0,
    stagePercentageComplete: 0,
    totalRows: 0,
  };

  const testImportingImportStatus: DataFileImportStatus = {
    status: 'STAGE_2',
    percentageComplete: 0,
    stagePercentageComplete: 0,
    totalRows: 100,
  };

  const testCompleteImportStatus: DataFileImportStatus = {
    status: 'COMPLETE',
    percentageComplete: 100,
    stagePercentageComplete: 100,
    totalRows: 100,
  };

  const testValidReplacementPlan: DataReplacementPlan = {
    valid: true,
    hasDataBlockAndReplacementHasAdditionalFilter: false,
    dataBlocks: [],
    footnotes: [],
    originalSubjectId: 'subject-1',
    replacementSubjectId: 'subject-1',
    apiDataSetVersionPlan: {
      id: '',
      dataSetId: '',
      name: '',
      version: '',
      status: '',
      valid: false,
      readyToPublish: false,
    },
    mapping: {
      indicators: { mappings: {}, candidates: {} },
      locations: { mappings: {}, candidates: {} },
      filters: { mappings: {}, candidates: {} },
    },
  };

  beforeEach(() => {
    releaseDataFileService.getDataSetUploads.mockResolvedValue([]);
    apiDataSetService.listDataSets.mockResolvedValue([]);
  });

  test('renders uploaded but not yet imported data files in the uploaded data files table', async () => {
    releaseDataFileService.getDataFiles.mockResolvedValue([]);
    releaseDataFileService.getDataSetUploads.mockResolvedValue([
      testDataSetUpload,
    ]);

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(releaseDataFileService.getDataSetUploads).toHaveBeenCalledWith(
      'release-1',
    );

    expect(await screen.findByText('Uploaded data files')).toBeInTheDocument();

    const fileTableRows = getAllFileTableRows('Data files');

    expect(fileTableRows).toHaveLength(2);

    expect(within(fileTableRows[1]).getAllByRole('cell')).toHaveLength(5);

    const fileTableRow = within(fileTableRows[1]);

    expect(
      fileTableRow.getByTestId('Test data set upload 1-title'),
    ).toHaveTextContent('Test data set upload 1');
    expect(
      fileTableRow.getByTestId('Test data set upload 1-size'),
    ).toHaveTextContent('200 B');
    expect(
      fileTableRow.getByTestId('Test data set upload 1-status'),
    ).toHaveTextContent('Pending review');
    expect(
      fileTableRow.getByTestId('Test data set upload 1-actions'),
    ).toHaveTextContent('View details');
    expect(
      fileTableRow.getByTestId('Test data set upload 1-actions'),
    ).toHaveTextContent('Delete files');
  });

  test('keeps a deleted pre-import upload listed until the refreshed list arrives', async () => {
    const { promise: testUploadsRequest, resolve: resolveUploads } =
      Promise.withResolvers<DataSetUpload[]>();
    releaseDataFileService.getDataFiles.mockResolvedValue([]);
    releaseDataFileService.getDataSetUploads
      .mockResolvedValueOnce([testDataSetUpload])
      .mockReturnValue(testUploadsRequest);
    releaseDataFileService.deleteDataSetUpload.mockResolvedValue();
    const { user } = renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );
    await user.click(
      await screen.findByRole('button', {
        name: 'Delete files for Test data set upload 1',
      }),
    );
    await user.click(
      within(screen.getByRole('dialog')).getByRole('button', {
        name: 'Confirm',
      }),
    );
    await waitFor(() =>
      expect(releaseDataFileService.getDataSetUploads).toHaveBeenCalledTimes(2),
    );
    expect(releaseDataFileService.deleteDataSetUpload).toHaveBeenCalledWith(
      'release-1',
      'upload-1',
    );
    expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(
      screen.getByTestId('Test data set upload 1-title'),
    ).toBeInTheDocument();
    await act(async () => {
      resolveUploads([]);
    });
    expect(
      await screen.findByText('No data files have been uploaded.'),
    ).toBeInTheDocument();
  });

  test('uses the submitted file order rather than the response after reordering', async () => {
    releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
    releaseDataFileService.updateDataFilesOrder.mockResolvedValue(
      testDataFiles,
    );
    const { user } = renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );
    await user.click(
      await screen.findByRole('button', { name: 'Reorder data files' }),
    );
    await user.click(screen.getByRole('button', { name: 'Reverse order' }));
    await user.click(screen.getByRole('button', { name: 'Confirm order' }));
    await screen.findByRole('button', { name: 'Reorder data files' });
    expect(releaseDataFileService.updateDataFilesOrder).toHaveBeenCalledWith(
      'release-1',
      ['data-2', 'data-1'],
    );
    const rows = getAllFileTableRows('Data files');
    expect(
      within(rows[1]).getByTestId('Test data 2-title'),
    ).toBeInTheDocument();
    expect(
      within(rows[2]).getByTestId('Test data 1-title'),
    ).toBeInTheDocument();
    expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(1);
  });

  test('renders imported data files in the uploaded data files table', async () => {
    releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
    releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
      testCompleteImportStatus,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
      'release-1',
    );

    expect(await screen.findByText('Uploaded data files')).toBeInTheDocument();

    const fileTableRows = getAllFileTableRows('Data files');

    expect(fileTableRows).toHaveLength(3);

    expect(
      within(screen.getByTestId('Data files table')).getByRole('columnheader', {
        name: 'API Status',
      }),
    ).toBeInTheDocument();

    expect(within(fileTableRows[1]).getAllByRole('cell')).toHaveLength(5);

    const fileTableRow1 = within(fileTableRows[1]);

    expect(fileTableRow1.getByTestId('Test data 1-title')).toHaveTextContent(
      'Test data 1',
    );
    expect(fileTableRow1.getByTestId('Test data 1-size')).toHaveTextContent(
      '50 Kb',
    );
    expect(fileTableRow1.getByTestId('Test data 1-status')).toHaveTextContent(
      'Complete',
    );

    const fileTableRow2 = within(fileTableRows[2]);

    expect(fileTableRow2.getByTestId('Test data 2-title')).toHaveTextContent(
      'Test data 2',
    );
    expect(fileTableRow2.getByTestId('Test data 2-size')).toHaveTextContent(
      '100 Kb',
    );
    expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
      'Complete',
    );
  });

  describe('highlighting data files', () => {
    beforeEach(() => {
      Element.prototype.scrollIntoView = jest.fn();
    });

    test('highlights the data files named in the query param once they have loaded', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);

      renderWithTestConfig(
        <MemoryRouter initialEntries={['/?highlightDataFile=data-2']}>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      await waitFor(() => {
        expect(fileTableRows[2]).toHaveClass('highlight');
      });
      expect(fileTableRows[2]).toHaveAttribute('id', 'data-file-row-data-2');
      expect(fileTableRows[1]).not.toHaveClass('highlight');
      expect(
        within(fileTableRows[2]).getByRole('button', {
          name: /View details/,
        }),
      ).toHaveFocus();
    });

    test('highlights a data file whose imported replacement is in the replacements table', async () => {
      const replacementDataFile = {
        ...testDataFiles[0],
        id: 'data-replacement-1',
        hasValidReplacementPlan: true,
      } as ReplacementDataFile;

      releaseDataFileService.getDataFiles.mockResolvedValue([
        {
          ...testDataFiles[0],
          replacedByDataFileId: replacementDataFile.id,
          replacedByDataFile: replacementDataFile,
        },
        testDataFiles[1],
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(replacementDataFile);
      dataReplacementService.getReplacementPlan.mockResolvedValue(
        testValidReplacementPlan,
      );

      renderWithTestConfig(
        <MemoryRouter initialEntries={['/?highlightDataFile=data-1']}>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const replacementRow = getAllFileTableRows('Data file replacements')[1];

      await waitFor(() => {
        expect(replacementRow).toHaveClass('highlight');
      });
      expect(replacementRow).toHaveAttribute('id', 'data-file-row-data-1');
      expect(
        within(replacementRow).getByRole('link', {
          name: 'View details for Test data 1',
        }),
      ).toHaveFocus();
    });
  });

  describe('API upload status', () => {
    const linkedDataFile: DataFile = {
      ...testDataFiles[0],
      publicApiCompatible: true,
      publicApiDataSetId: 'api-dataset-1',
      publicApiDataSetVersion: '1.0',
    };

    function makeApiDataSet(
      status: DataSetDraftVersionStatus | 'Published',
    ): ApiDataSetSummary {
      const dataSet: ApiDataSetSummary = {
        id: 'api-dataset-1',
        title: 'Test data 1',
        summary: 'Test summary',
        status: status === 'Published' ? 'Published' : 'Draft',
        previousReleaseIds: [],
      };

      if (status === 'Published') {
        return {
          ...dataSet,
          latestLiveVersion: {
            id: 'api-version-1',
            version: '1.0',
            type: 'Major',
            status: 'Published',
            file: {
              id: 'data-1',
              title: 'Test data 1',
            },
            published: '2026-10-01',
            releaseVersion: {
              id: 'release-1',
              title: 'Test release',
            },
          },
        };
      }

      return {
        ...dataSet,
        draftVersion: {
          id: 'api-version-1',
          version: '1.0',
          type: 'Major',
          status,
        },
      };
    }

    function renderUploads() {
      return renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );
    }

    test.each([
      ['Processing', 'API Draft'],
      ['Draft', 'API Ready'],
      ['Published', 'API Live'],
    ] as const)(
      'displays %s API versions as %s',
      async (versionStatus, expectedStatus) => {
        releaseDataFileService.getDataFiles.mockResolvedValue([
          linkedDataFile,
          testDataFiles[1],
        ]);

        apiDataSetService.listDataSets.mockResolvedValue([
          makeApiDataSet(versionStatus),
        ]);

        renderUploads();

        expect(await screen.findByText(expectedStatus)).toBeInTheDocument();

        expect(apiDataSetService.listDataSets).toHaveBeenCalledWith(
          'publication-1',
        );

        const linkedStatusCell = screen.getByTestId('Test data 1-status');
        const linkedApiStatusCell = screen.getByTestId(
          'Test data 1-api-status',
        );

        expect(linkedStatusCell).toHaveTextContent('Complete');
        expect(linkedStatusCell).not.toHaveTextContent(expectedStatus);
        expect(linkedApiStatusCell).toHaveTextContent(expectedStatus);

        const unlinkedStatusCell = screen.getByTestId('Test data 2-status');
        const unlinkedApiStatusCell = screen.getByTestId(
          'Test data 2-api-status',
        );

        expect(unlinkedStatusCell).toHaveTextContent('Complete');
        expect(unlinkedApiStatusCell).toHaveTextContent('N/A');
      },
    );

    test('displays N/A for compatible but unlinked data files', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        {
          ...testDataFiles[0],
          publicApiCompatible: true,
        },
      ]);

      apiDataSetService.listDataSets.mockResolvedValue([
        makeApiDataSet('Draft'),
      ]);

      renderUploads();

      expect(await screen.findByTestId('Test data 1-status')).toHaveTextContent(
        'Complete',
      );

      expect(screen.getByTestId('Test data 1-api-status')).toHaveTextContent(
        'N/A',
      );
      expect(screen.queryByText('API Ready')).not.toBeInTheDocument();
      expect(screen.queryByText('API Draft')).not.toBeInTheDocument();
      expect(screen.queryByText('API Live')).not.toBeInTheDocument();
    });

    test('displays N/A when the API version does not match', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        {
          ...linkedDataFile,
          publicApiDataSetVersion: '2.0',
        },
      ]);

      apiDataSetService.listDataSets.mockResolvedValue([
        makeApiDataSet('Draft'),
      ]);

      renderUploads();

      expect(await screen.findByTestId('Test data 1-status')).toHaveTextContent(
        'Complete',
      );

      await waitFor(() => {
        expect(apiDataSetService.listDataSets).toHaveBeenCalled();
      });

      expect(screen.getByTestId('Test data 1-api-status')).toHaveTextContent(
        'N/A',
      );
      expect(screen.queryByText('API Ready')).not.toBeInTheDocument();
    });

    test('displays API live for an older published version', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([linkedDataFile]);

      const publishedDataSet = makeApiDataSet('Published');

      apiDataSetService.listDataSets.mockResolvedValue([
        {
          ...publishedDataSet,
          latestLiveVersion: {
            ...publishedDataSet.latestLiveVersion!,
            id: 'api-version-2',
            version: '2.0',
          },
        },
      ]);

      renderUploads();

      expect(await screen.findByText('API Live')).toBeInTheDocument();

      const statusCell = screen.getByTestId('Test data 1-status');

      const apiStatusCell = screen.getByTestId('Test data 1-api-status');

      expect(statusCell).toHaveTextContent('Complete');
      expect(apiStatusCell).toHaveTextContent(/API Live/i);
    });

    test('displays N/A for a failed API draft version', async () => {
      const { promise, resolve } = Promise.withResolvers<ApiDataSetSummary[]>();

      releaseDataFileService.getDataFiles.mockResolvedValue([linkedDataFile]);

      apiDataSetService.listDataSets.mockReturnValue(promise);

      renderUploads();

      await waitFor(() => {
        expect(apiDataSetService.listDataSets).toHaveBeenCalledWith(
          'publication-1',
        );
      });

      await act(async () => {
        resolve([makeApiDataSet('Failed')]);
      });

      const apiStatusCell = screen.getByTestId('Test data 1-api-status');

      expect(apiStatusCell).toHaveTextContent('N/A');
    });

    test('displays API Live for a deprecated API version', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([linkedDataFile]);

      const publishedDataSet = makeApiDataSet('Published');

      apiDataSetService.listDataSets.mockResolvedValue([
        {
          ...publishedDataSet,
          status: 'Deprecated',
          latestLiveVersion: {
            ...publishedDataSet.latestLiveVersion!,
            status: 'Deprecated',
          },
        },
      ]);

      renderUploads();

      expect(await screen.findByText('API Live')).toBeInTheDocument();

      const apiStatusCell = screen.getByTestId('Test data 1-api-status');

      expect(apiStatusCell).toHaveTextContent('API Live');

      expect(screen.getByTestId('Test data 1-status')).toHaveTextContent(
        'Complete',
      );
    });

    test('does not fetch API data sets for unlinked uploads', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);

      renderUploads();

      expect(
        await screen.findByTestId('Test data 1-status'),
      ).toBeInTheDocument();

      expect(apiDataSetService.listDataSets).not.toHaveBeenCalled();
    });
  });

  test('renders data files replacements table with uploaded but not yet imported replacements', async () => {
    const replacementDataSetUpload = {
      ...testDataSetUpload,
      replacingFileId: 'replacement-id',
    } as DataSetUpload;

    releaseDataFileService.getDataFiles.mockResolvedValue([]);

    releaseDataFileService.getDataSetUploads.mockResolvedValue([
      replacementDataSetUpload,
    ]);

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(releaseDataFileService.getDataSetUploads).toHaveBeenCalledTimes(1);

    expect(
      await screen.findByRole('caption', { name: 'Data file replacements' }),
    ).toBeInTheDocument();

    const replacementRows = getAllFileTableRows('Data file replacements');

    expect(replacementRows).toHaveLength(2);

    const replacementRow = within(replacementRows[1]);

    expect(
      replacementRow.getByTestId('Test data set upload 1-title'),
    ).toHaveTextContent('Test data set upload 1');
    expect(
      replacementRow.getByTestId('Test data set upload 1-size'),
    ).toHaveTextContent('200 B');
    expect(
      replacementRow.getByTestId('Test data set upload 1-status'),
    ).toHaveTextContent('Pending review');
    expect(
      replacementRow.getByTestId('Test data set upload 1-actions'),
    ).toHaveTextContent('View details for Test data set upload 1');
    expect(
      replacementRow.getByTestId('Test data set upload 1-actions'),
    ).toHaveTextContent('Cancel replacement for Test data set upload 1');
    expect(
      replacementRow.getByTestId('Test data set upload 1-actions'),
    ).not.toHaveTextContent('Confirm replacement for Test data set upload 1');
  });

  test('renders data files replacements table with imported replacements', async () => {
    const replacementDataFile1 = {
      ...testDataFiles[0],
      id: 'data-replacement-1',
      hasValidReplacementPlan: true,
    } as ReplacementDataFile;
    const originalDataFile1 = {
      ...testDataFiles[0],
      replacedByDataFileId: replacementDataFile1.id,
      replacedByDataFile: replacementDataFile1,
    };

    const replacementDataFile2 = {
      ...testDataFiles[1],
      id: 'data-replacement-2',
      hasValidReplacementPlan: true,
    } as ReplacementDataFile;
    const originalDataFile2 = {
      ...testDataFiles[1],
      replacedByDataFileId: replacementDataFile2.id,
      replacedByDataFile: replacementDataFile2,
    };

    releaseDataFileService.getDataFiles.mockResolvedValue([
      originalDataFile1,
      originalDataFile2,
    ]);

    releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
      testCompleteImportStatus,
    );

    releaseDataFileService.getDataFile.mockResolvedValueOnce(
      replacementDataFile1,
    );

    releaseDataFileService.getDataFile.mockResolvedValueOnce(
      replacementDataFile2,
    );

    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Uploaded data files')).toBeInTheDocument();

    expect(
      await screen.findByRole('button', {
        name: 'Confirm all valid replacements',
      }),
    ).toBeInTheDocument();

    expect(await screen.findByText('Test data 2')).toBeInTheDocument();

    const replacementRows = getAllFileTableRows('Data file replacements');

    expect(replacementRows).toHaveLength(3);

    const replacementRow1 = within(replacementRows[1]);

    expect(replacementRow1.getByTestId('Title')).toHaveTextContent(
      'Test data 1',
    );
    expect(replacementRow1.getByTestId('Size')).toHaveTextContent('50 Kb');
    expect(replacementRow1.getByTestId('Status')).toHaveTextContent('Ready');
    expect(replacementRow1.getByTestId('Actions')).toHaveTextContent(
      'View details for Test data 1',
    );
    expect(replacementRow1.getByTestId('Actions')).toHaveTextContent(
      'Cancel replacement for Test data 1',
    );
    expect(replacementRow1.getByTestId('Actions')).toHaveTextContent(
      'Confirm replacement for Test data 1',
    );

    const replacementRow2 = within(replacementRows[2]);

    expect(replacementRow2.getByTestId('Title')).toHaveTextContent(
      'Test data 2',
    );
    expect(replacementRow2.getByTestId('Size')).toHaveTextContent('100 Kb');
    expect(replacementRow2.getByTestId('Status')).toHaveTextContent('Ready');
    expect(replacementRow2.getByTestId('Actions')).toHaveTextContent(
      'View details for Test data 2',
    );
    expect(replacementRow2.getByTestId('Actions')).toHaveTextContent(
      'Cancel replacement for Test data 2',
    );
    expect(replacementRow2.getByTestId('Actions')).toHaveTextContent(
      'Confirm replacement for Test data 2',
    );

    // If a data set import is complete and plan valid, these calls are unnecessary...
    expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
      'release-1',
    );
    expect(releaseDataFileService.getDataFile).toHaveBeenCalledWith(
      'release-1',
      'data-replacement-1',
    );
    expect(releaseDataFileService.getDataFile).toHaveBeenCalledWith(
      'release-1',
      'data-replacement-2',
    );
    expect(dataReplacementService.getReplacementPlan).toHaveBeenCalledWith(
      'release-1',
      'data-1',
    );
    expect(dataReplacementService.getReplacementPlan).toHaveBeenCalledWith(
      'release-1',
      'data-2',
    );
  });

  test('renders data files and data file replacements tables', async () => {
    const replacementDataFile1 = {
      ...testDataFiles[0],
      id: 'data-replacement-1',
      hasValidReplacementPlan: true,
    } as ReplacementDataFile;
    const originalDataFile1 = {
      ...testDataFiles[0],
      replacedByDataFileId: replacementDataFile1.id,
      replacedByDataFile: replacementDataFile1,
    };

    releaseDataFileService.getDataFiles.mockResolvedValue([
      originalDataFile1,
      testDataFiles[1],
    ]);

    releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
      testCompleteImportStatus,
    );

    releaseDataFileService.getDataFile.mockResolvedValue(replacementDataFile1);

    dataReplacementService.getReplacementPlan.mockResolvedValue(
      testValidReplacementPlan,
    );

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Uploaded data files')).toBeInTheDocument();
    expect(await screen.findByText('Test data 1')).toBeInTheDocument();

    const replacementRows = getAllFileTableRows('Data file replacements');

    expect(replacementRows).toHaveLength(2);

    const replacementRow1 = within(replacementRows[1]);

    expect(replacementRow1.getByTestId('Title')).toHaveTextContent(
      'Test data 1',
    );
    expect(replacementRow1.getByTestId('Size')).toHaveTextContent('50 Kb');
    expect(replacementRow1.getByTestId('Status')).toHaveTextContent('Ready');

    const fileTableRows = getAllFileTableRows('Data files');

    expect(fileTableRows).toHaveLength(2);

    const fileTableRow2 = within(fileTableRows[1]);

    expect(fileTableRow2.getByTestId('Test data 2-title')).toHaveTextContent(
      'Test data 2',
    );
    expect(fileTableRow2.getByTestId('Test data 2-size')).toHaveTextContent(
      '100 Kb',
    );
    expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
      'Complete',
    );
  });

  test('renders empty message when there are no data files', async () => {
    releaseDataFileService.getDataFiles.mockResolvedValue([]);

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(
      await screen.findByText('No data files have been uploaded.'),
    ).toBeInTheDocument();

    expect(screen.queryByText('Uploaded data files')).not.toBeInTheDocument();
  });

  test('renders error message when fetch request fails', async () => {
    releaseDataFileService.getDataFiles.mockRejectedValue(
      new Error('Something went wrong'),
    );

    renderWithTestConfig(
      <MemoryRouter>
        <ReleaseDataUploadsSection
          publicationId="publication-1"
          releaseVersionId="release-1"
          canUpdateRelease
        />
      </MemoryRouter>,
    );

    expect(
      await screen.findByText('Failed to fetch data files.'),
    ).toBeInTheDocument();

    expect(screen.queryByText('Uploaded data files')).not.toBeInTheDocument();
  });

  describe('view details modal', () => {
    test('renders details of data file when opened', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([testDataFiles[1]]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
        'release-1',
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const dataFileRows = getAllFileTableRows('Data files');

      expect(dataFileRows).toHaveLength(2);

      const dataFileRow = within(dataFileRows[1]);

      await user.click(
        dataFileRow.getByRole('button', {
          name: 'View details for Test data 2',
        }),
      );

      expect(await screen.findByText('Data file details')).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(modal.getByTestId('Title')).toHaveTextContent('Test data 2');

      expect(
        within(modal.getByTestId('Data file')).getByRole('button'),
      ).toHaveTextContent('data-2.csv');
      expect(
        within(modal.getByTestId('Meta file')).getByRole('button'),
      ).toHaveTextContent('data-2.meta.csv');

      expect(modal.getByTestId('Size')).toHaveTextContent('100 Kb');
      expect(modal.getByTestId('Number of rows')).toHaveTextContent('200');
      expect(modal.getByTestId('Status')).toHaveTextContent('Complete');

      expect(
        within(modal.getByTestId('Uploaded by')).getByRole('link', {
          name: 'user2@test.com',
        }),
      ).toHaveAttribute('href', 'mailto:user2@test.com');

      expect(modal.getByTestId('Date uploaded')).toHaveTextContent(
        '1 July 2020, 12:00',
      );
    });
  });

  describe('deleting data file', () => {
    test('does not render delete files button if file is not ready for deletion', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], status: 'QUEUED' },
        testDataFiles[1],
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );

      renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      const fileTableRow1 = within(fileTableRows[1]);

      expect(fileTableRow1.getByTestId('Test data 1-status')).toHaveTextContent(
        'Queued',
      );
      expect(
        fileTableRow1.queryByRole('button', {
          name: 'Delete files for Test data 1',
        }),
      ).not.toBeInTheDocument();

      const fileTableRow2 = within(fileTableRows[2]);

      expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
        'Complete',
      );
      expect(
        fileTableRow2.getByRole('button', {
          name: 'Delete files for Test data 2',
        }),
      ).toBeInTheDocument();
    });

    test('clicking delete files button shows modal to confirm deletion plan', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDeleteDataFilePlan.mockResolvedValue({
        deleteDataBlockPlan: {
          dependentDataBlocks: [
            {
              contentSectionHeading: 'Test section 1',
              name: 'Test data block 1',
              infographicFilesInfo: [],
              isKeyStatistic: true,
            },
            {
              contentSectionHeading: 'Test section 2',
              name: 'Test data block 2',
              infographicFilesInfo: [],
              isKeyStatistic: false,
              featuredTable: {
                name: 'Test data block 2 featured table',
                description: 'Test data block 2 featured table description',
              },
            },
          ],
        },
        footnoteIds: ['footnote-1'],
      });

      releaseDataFileService.getDataFile.mockResolvedValue(testDataFiles[1]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      expect(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Delete files for Test data 2',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Delete files for Test data 2',
        }),
      );

      expect(
        releaseDataFileService.getDeleteDataFilePlan,
      ).toHaveBeenCalledTimes(1);

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByText('Confirm deletion of selected data files'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.queryByText('This data file is currently being replaced.'),
      ).not.toBeInTheDocument();

      expect(
        modal.queryByText('Cancel the replacement first.'),
      ).not.toBeInTheDocument();

      expect(
        modal.getByText('Confirm deletion of selected data files'),
      ).toBeInTheDocument();

      expect(
        modal.getByText('The following data blocks will also be deleted:'),
      ).toBeInTheDocument();

      const dataBlocks = modal.getAllByRole('listitem');

      expect(dataBlocks[0]).toHaveTextContent('Test data block 1');
      expect(dataBlocks[0]).toHaveTextContent(
        'It will also be removed from the "Test section 1" content section.',
      );
      expect(dataBlocks[0]).toHaveTextContent(
        'A key statistic associated with this data block will be removed.',
      );
      expect(dataBlocks[0]).not.toHaveTextContent('The featured table ');

      expect(dataBlocks[1]).toHaveTextContent('Test data block 2');
      expect(dataBlocks[1]).toHaveTextContent(
        'It will also be removed from the "Test section 2" content section.',
      );
      expect(dataBlocks[1]).not.toHaveTextContent(
        'A key statistic associated with this data block will be removed.',
      );
      expect(dataBlocks[1]).toHaveTextContent(
        'The featured table "Test data block 2 featured table" using this data block will be removed.',
      );

      expect(
        modal.getByText('1 footnote will be removed or updated.'),
      ).toBeInTheDocument();
    });

    test('confirming deletion removes the data file section', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDeleteDataFilePlan.mockResolvedValue({
        deleteDataBlockPlan: {
          dependentDataBlocks: [],
        },
        footnoteIds: [],
      });
      releaseDataFileService.deleteDataFiles.mockResolvedValue();

      releaseDataFileService.getDataFile.mockResolvedValue(testDataFiles[1]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      let fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      expect(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Delete files for Test data 2',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Delete files for Test data 2',
        }),
      );

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByText('Confirm deletion of selected data files'),
      ).toBeInTheDocument();

      await user.click(
        within(screen.getByRole('dialog')).getByRole('button', {
          name: 'Confirm',
        }),
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      expect(
        within(fileTableRows[1]).getByTestId('Test data 1-title'),
      ).toHaveTextContent('Test data 1');
      expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(1);
      expect(releaseDataFileService.getDataSetUploads).toHaveBeenCalledTimes(1);
    });

    test('does not allow deleting files when it is being replaced', async () => {
      const dataFileBeingReplaced = {
        ...testDataFiles[0],
        replacementInProgress: true,
      };

      releaseDataFileService.getDataFiles.mockResolvedValue([
        dataFileBeingReplaced,
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDeleteDataFilePlan.mockResolvedValue({
        deleteDataBlockPlan: {
          dependentDataBlocks: [],
        },
        footnoteIds: [],
      });
      releaseDataFileService.getDataFile.mockResolvedValue(
        dataFileBeingReplaced,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      await user.click(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Delete files for Test data 1',
        }),
      );

      expect(
        releaseDataFileService.getDeleteDataFilePlan,
      ).toHaveBeenCalledTimes(1);

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByText('Confirm deletion of selected data files'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText('This data file is currently being replaced.'),
      ).toBeInTheDocument();

      expect(
        modal.getByText('Cancel the replacement first.'),
      ).toBeInTheDocument();

      expect(
        modal.getByRole('button', { name: 'Confirm' }),
      ).toBeInTheDocument();

      expect(modal.getByRole('button', { name: 'Confirm' })).toBeDisabled();

      expect(modal.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
    });

    test('does not allow deleting files when linked to an API data set', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], publicApiDataSetId: 'test-data-set-id' },
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      await user.click(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Delete files for Test data 1',
        }),
      );

      expect(
        await screen.findByText('Cannot delete files'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText(
          'This data file has an API data set linked to it. Please remove the API data set before deleting.',
        ),
      ).toBeInTheDocument();

      expect(
        modal.getByRole('link', { name: 'Go to API data set' }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/test-data-set-id',
      );
    });

    test('shows contact EES team message when linked to an API data set and user cannot manage API data sets', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], publicApiDataSetId: 'test-data-set-id' },
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
        testAnalystUser,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      await user.click(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Delete files for Test data 1',
        }),
      );

      expect(
        await screen.findByText('Cannot delete files'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText(
          /This data file has an API data set linked to it\. It will need removing before the data file can be deleted\./,
        ),
      ).toBeInTheDocument();

      expect(
        modal.getByRole('link', {
          name: 'explore.statistics@education.gov.uk',
        }),
      ).toHaveAttribute('href', 'mailto:explore.statistics@education.gov.uk');

      expect(
        modal.getByRole('link', { name: 'Go to API data set' }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/api-data-sets/test-data-set-id',
      );
    });
  });

  describe('editing data file title', () => {
    test('does not render edit title button if file is not ready for editing', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], status: 'QUEUED' },
        testDataFiles[1],
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );

      renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      const fileTableRow1 = within(fileTableRows[1]);

      expect(fileTableRow1.getByTestId('Test data 1-status')).toHaveTextContent(
        'Queued',
      );
      expect(
        fileTableRow1.queryByRole('button', {
          name: 'Edit title for Test data 1',
        }),
      ).not.toBeInTheDocument();

      const fileTableRow2 = within(fileTableRows[2]);

      expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
        'Complete',
      );
      expect(
        fileTableRow2.getByRole('button', {
          name: 'Edit title for Test data 2',
        }),
      ).toBeInTheDocument();
    });

    test('clicking edit title button shows modal to edit title', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(testDataFiles[1]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      expect(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Edit title for Test data 2',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Edit title for Test data 2',
        }),
      );

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByRole('heading', {
          name: 'Edit title',
        }),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.queryByText('This data file is currently being replaced.'),
      ).not.toBeInTheDocument();

      expect(
        modal.queryByText('Cancel or complete the replacement first.'),
      ).not.toBeInTheDocument();

      expect(modal.getByLabelText('Title')).toBeInTheDocument();

      expect(modal.getByLabelText('Title')).toHaveValue('Test data 2');

      user.type(modal.getByLabelText('Title'), 'Test data 2 updated');

      expect(
        modal.getByText('You have 109 characters remaining'),
      ).toBeInTheDocument();

      expect(releaseDataFileService.updateFile).not.toHaveBeenCalled();

      await user.click(screen.getByRole('button', { name: 'Save changes' }));

      await waitFor(() =>
        expect(releaseDataFileService.updateFile).toHaveBeenCalledTimes(1),
      );

      await waitFor(() =>
        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(2),
      );
    });

    test('does not allow editing titles when it is being replaced', async () => {
      const dataFileBeingReplaced = {
        ...testDataFiles[0],
        replacementInProgress: true,
      };
      releaseDataFileService.getDataFiles.mockResolvedValue([
        dataFileBeingReplaced,
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(
        dataFileBeingReplaced,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      expect(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Edit title for Test data 1',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Edit title for Test data 1',
        }),
      );

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByRole('heading', {
          name: 'Edit title',
        }),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText('This data file is currently being replaced.'),
      ).toBeInTheDocument();

      expect(
        modal.getByText('Cancel or complete the replacement first.'),
      ).toBeInTheDocument();

      expect(modal.queryByLabelText('Title')).not.toBeInTheDocument();

      expect(
        modal.getByRole('button', { name: 'Save changes' }),
      ).toBeInTheDocument();
      expect(
        modal.getByRole('button', { name: 'Save changes' }),
      ).toBeDisabled();

      expect(modal.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
    });
  });

  describe('replacing data file', () => {
    test('does not render replace data button if file is not ready for replacing', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], status: 'QUEUED' },
        testDataFiles[1],
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );

      renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      const fileTableRow1 = within(fileTableRows[1]);

      expect(fileTableRow1.getByTestId('Test data 1-status')).toHaveTextContent(
        'Queued',
      );
      expect(
        fileTableRow1.queryByRole('button', {
          name: 'Edit title for Test data 1',
        }),
      ).not.toBeInTheDocument();

      const fileTableRow2 = within(fileTableRows[2]);

      expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
        'Complete',
      );
      expect(
        fileTableRow2.getByRole('button', {
          name: 'Replace data for Test data 2',
        }),
      ).toBeInTheDocument();
    });

    test('clicking replace data title button shows modal to replace data', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(testDataFiles[1]);
      // Uploading the replacement below flips `data-1` back to `QUEUED`, which
      // restarts its importer polling and so triggers a status change.
      permissionService.getDataFilePermissions.mockResolvedValue(
        {} as DataFilePermissions,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(3);

      expect(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Replace data for Test data 2',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[2]).getByRole('button', {
          name: 'Replace data for Test data 2',
        }),
      );

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByRole('heading', {
          name: 'Replace data',
        }),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.queryByText('This data file is currently being replaced.'),
      ).not.toBeInTheDocument();

      expect(
        modal.queryByText('Cancel the replacement first.'),
      ).not.toBeInTheDocument();

      // Don't expect to see a visible title input for a replacement. It inherits the title
      // of the data set being replaced.
      expect(modal.queryByLabelText('Data file title')).not.toBeInTheDocument();

      expect(modal.getByLabelText('CSV files')).toBeInTheDocument();

      /**
       *
       */

      const zipFile = new File(['test'], 'test-data.zip', {
        type: 'application/zip',
      });

      await user.click(modal.getByLabelText('ZIP file'));

      await user.upload(
        modal.getByTestId('file-input-dataFileReplacementUploadForm-zipFile'),
        zipFile,
      );

      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], status: 'QUEUED' },
        {
          ...testDataFiles[1],
          replacementInProgress: true,
        },
      ]);

      await user.click(
        modal.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() =>
        expect(
          releaseDataFileService.uploadZippedDataSetFilePair,
        ).toHaveBeenCalledWith('release-1', {
          title: 'Test data 2',
          zipFile,
        } as UploadZipDataFileRequest),
      );

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

      await waitFor(() =>
        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(2),
      );

      const updatedFileTableRows = getAllFileTableRows('Data files');

      // Expect the data file being replaced to still be in the Data files table.
      expect(updatedFileTableRows).toHaveLength(3);

      const fileTableRow2 = within(updatedFileTableRows[2]);

      // await waitFor(() =>
      //   expect(
      //     releaseDataFileService.getDataFileImportStatus,
      //   ).toHaveBeenCalledWith('release-1', 'file-2'),
      // );

      expect(fileTableRow2.getByTestId('Test data 2-status')).toHaveTextContent(
        'Replacing',
      );
    });

    test('does not allow replacing data when it is already being replaced', async () => {
      const dataFileBeingReplaced = {
        ...testDataFiles[0],
        replacementInProgress: true,
      };
      releaseDataFileService.getDataFiles.mockResolvedValue([
        dataFileBeingReplaced,
      ]);
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(
        dataFileBeingReplaced,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      expect(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Replace data for Test data 1',
        }),
      ).toBeInTheDocument();

      await user.click(
        within(fileTableRows[1]).getByRole('button', {
          name: 'Replace data for Test data 1',
        }),
      );

      expect(releaseDataFileService.getDataFile).toHaveBeenCalledTimes(1);

      expect(
        await screen.findByRole('heading', {
          name: 'Replace data',
        }),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText('This data file is currently being replaced.'),
      ).toBeInTheDocument();

      expect(
        modal.getByText('Cancel the replacement first.'),
      ).toBeInTheDocument();

      expect(modal.queryByLabelText('CSV files')).not.toBeInTheDocument();

      expect(
        modal.getByRole('button', { name: 'Upload data files' }),
      ).toBeInTheDocument();
      expect(
        modal.getByRole('button', { name: 'Upload data files' }),
      ).toBeDisabled();

      expect(modal.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();
    });
  });

  describe('uploading data file', () => {
    beforeEach(() => {
      releaseDataFileService.getDataFiles.mockResolvedValue(testDataFiles);
    });

    test('show validation message when no subject title', async () => {
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      expect(
        await screen.findByText('Enter a title', {
          selector: '#dataFileUploadForm-title-error',
        }),
      ).toBeInTheDocument();
    });

    test('cannot submit with invalid values when trying to upload CSV files', async () => {
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      expect(await screen.findByText('There is a problem')).toBeInTheDocument();

      expect(
        releaseDataFileService.uploadDataSetFilePair,
      ).not.toHaveBeenCalled();

      expect(
        screen.getByText('Enter a title', {
          selector: '#dataFileUploadForm-title-error',
        }),
      ).toBeInTheDocument();

      expect(
        screen.getByText('Choose a data file', {
          selector: '#dataFileUploadForm-dataFile-error',
        }),
      ).toBeInTheDocument();
      expect(
        screen.getByText('Choose a metadata file', {
          selector: '#dataFileUploadForm-metadataFile-error',
        }),
      ).toBeInTheDocument();
      expect(
        screen.queryByText('Choose a ZIP file that is not empty', {
          selector: '#dataFileUploadForm-metadataFile-error',
        }),
      ).not.toBeInTheDocument();
    });

    test('cannot submit with invalid values when trying to upload ZIP file', async () => {
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      await user.click(screen.getByLabelText('ZIP file'));
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      expect(await screen.findByText('There is a problem')).toBeInTheDocument();

      expect(
        releaseDataFileService.uploadZippedDataSetFilePair,
      ).not.toHaveBeenCalled();

      expect(
        screen.getByText('Enter a title', {
          selector: '#dataFileUploadForm-title-error',
        }),
      ).toBeInTheDocument();

      expect(
        screen.queryByText('Choose a data file that is not empty', {
          selector: '#dataFileUploadForm-dataFile-error',
        }),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByText('Choose a metadata file that is not empty', {
          selector: '#dataFileUploadForm-metadataFile-error',
        }),
      ).not.toBeInTheDocument();

      expect(
        screen.getByText('Choose a zip file', {
          selector: '#dataFileUploadForm-zipFile-error',
        }),
      ).toBeInTheDocument();
    });

    test('cannot submit with invalid values when trying to upload bulk ZIP file', async () => {
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      await user.click(screen.getByLabelText('Bulk ZIP upload'));
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      expect(await screen.findByText('There is a problem')).toBeInTheDocument();

      expect(
        releaseDataFileService.uploadBulkZipDataSetFile,
      ).not.toHaveBeenCalled();

      expect(
        screen.getByText('Choose a zip file', {
          selector: '#dataFileUploadForm-bulkZipFile-error',
        }),
      ).toBeInTheDocument();
    });

    test('successful import with CSV files refetches data files', async () => {
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      const dataFile = new File(['test'], 'test-data.csv', {
        type: 'text/csv',
      });
      const metadataFile = new File(['test'], 'test-data.meta.csv', {
        type: 'text/csv',
      });
      await user.type(screen.getByLabelText('Data file title'), 'Test title');
      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-dataFile'),
        dataFile,
      );
      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-metadataFile'),
        metadataFile,
      );
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() => {
        expect(
          releaseDataFileService.uploadDataSetFilePair,
        ).toHaveBeenCalledWith('release-1', {
          title: 'Test title',
          dataFile,
          metadataFile,
        } as UploadDataFilesRequest);

        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
          'release-1',
        );
      });
    });

    test('successful import with zip file refetches data files', async () => {
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      const zipFile = new File(['test'], 'test-data.zip', {
        type: 'application/zip',
      });

      await user.type(
        screen.getByLabelText('Data file title'),
        'Test zip title',
      );

      await user.click(screen.getByLabelText('ZIP file'));

      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-zipFile'),
        zipFile,
      );
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() => {
        expect(
          releaseDataFileService.uploadZippedDataSetFilePair,
        ).toHaveBeenCalledWith('release-1', {
          title: 'Test zip title',
          zipFile,
        } as UploadZipDataFileRequest);

        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
          'release-1',
        );
      });
    });

    test('successful import with bulk zip file refetches data files', async () => {
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      const zipFile = new File(['test'], 'test-data.zip', {
        type: 'application/zip',
      });

      await user.click(screen.getByLabelText('Bulk ZIP upload'));

      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-bulkZipFile'),
        zipFile,
      );
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() => {
        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
          'release-1',
        );
      });
    });

    test('updates the file size after importing CSV file when status changes', async () => {
      // we don't display rows :/
      releaseDataFileService.getDataFileImportStatus
        .mockResolvedValue(testQueuedImportStatus)
        .mockResolvedValueOnce(testImportingImportStatus);

      const testUploadedDataFile2 = {
        ...testImportedDataFile,
        title: 'Test title 2',
      };

      releaseDataFileService.getDataFiles.mockResolvedValue([
        ...testDataFiles,
        testUploadedDataFile2,
      ]);

      permissionService.getDataFilePermissions.mockResolvedValue(
        {} as DataFilePermissions,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      const dataFile = new File(['test'], 'test-data.csv', {
        type: 'text/csv',
      });
      const metadataFile = new File(['test'], 'test-data.meta.csv', {
        type: 'text/csv',
      });

      await user.type(screen.getByLabelText('Data file title'), 'Test title');
      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-dataFile'),
        dataFile,
      );
      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-metadataFile'),
        metadataFile,
      );
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() => {
        expect(
          releaseDataFileService.uploadDataSetFilePair,
        ).toHaveBeenCalledWith('release-1', {
          title: 'Test title',
          dataFile,
          metadataFile,
        } as UploadDataFilesRequest);

        expect(releaseDataFileService.getDataFiles).toHaveBeenCalledWith(
          'release-1',
        );
      });

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(4);

      const fileTableRow3 = within(fileTableRows[3]);

      await waitFor(() =>
        expect(
          releaseDataFileService.getDataFileImportStatus,
        ).toHaveBeenCalledWith('release-1', 'file-1'),
      );

      expect(fileTableRow3.getByTestId('Test title 2-size')).toHaveTextContent(
        '150 Kb',
      );
    });

    test('updates the file size after importing ZIP file when status changes', async () => {
      releaseDataFileService.getDataFileImportStatus
        .mockResolvedValue(testQueuedImportStatus)
        .mockResolvedValueOnce(testImportingImportStatus);

      const testUploadedDataFile2 = {
        ...testImportedDataFile,
        title: 'Test title 2',
      };

      releaseDataFileService.getDataFiles.mockResolvedValue([
        ...testDataFiles,
        testUploadedDataFile2,
      ]);

      permissionService.getDataFilePermissions.mockResolvedValue(
        {} as DataFilePermissions,
      );

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      const zipFile = new File(['test'], 'test-data.zip', {
        type: 'application/zip',
      });

      await user.type(screen.getByLabelText('Data file title'), 'Test title');

      await user.click(screen.getByLabelText('ZIP file'));

      await user.upload(
        screen.getByTestId('file-input-dataFileUploadForm-zipFile'),
        zipFile,
      );
      await user.click(
        screen.getByRole('button', { name: 'Upload data files' }),
      );

      await waitFor(() =>
        expect(
          releaseDataFileService.uploadZippedDataSetFilePair,
        ).toHaveBeenCalledWith('release-1', {
          title: 'Test title',
          zipFile,
        } as UploadZipDataFileRequest),
      );

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(4);

      const fileTableRow3 = within(fileTableRows[3]);

      await waitFor(() =>
        expect(
          releaseDataFileService.getDataFileImportStatus,
        ).toHaveBeenCalledWith('release-1', 'file-1'),
      );

      expect(fileTableRow3.getByTestId('Test title 2-size')).toHaveTextContent(
        '150 Kb',
      );
    });

    describe('permissions during upload', () => {
      test('cancel button is available when permissions allow it ', async () => {
        releaseDataFileService.getDataFiles.mockResolvedValue([
          {
            ...testImportedDataFile,
            permissions: {
              canCancelImport: true,
            },
          },
        ]);
        releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
          testQueuedImportStatus,
        );

        renderWithTestConfig(
          <MemoryRouter>
            <ReleaseDataUploadsSection
              publicationId="publication-1"
              releaseVersionId="release-1"
              canUpdateRelease
            />
          </MemoryRouter>,
        );

        expect(
          await screen.findByText('Uploaded data files'),
        ).toBeInTheDocument();

        const fileTableRows = getAllFileTableRows('Data files');

        expect(fileTableRows).toHaveLength(2);

        const fileTableRow = within(fileTableRows[1]);

        expect(
          fileTableRow.getByRole('button', { name: 'Cancel' }),
        ).toBeInTheDocument();
      });

      test('cancel button is not available when permissions do not allow it', async () => {
        releaseDataFileService.getDataFiles.mockResolvedValue([
          {
            ...testImportedDataFile,
            permissions: {
              canCancelImport: false,
            },
          },
        ]);
        releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
          testQueuedImportStatus,
        );

        renderWithTestConfig(
          <MemoryRouter>
            <ReleaseDataUploadsSection
              publicationId="publication-1"
              releaseVersionId="release-1"
              canUpdateRelease
            />
          </MemoryRouter>,
        );

        expect(
          await screen.findByText('Uploaded data files'),
        ).toBeInTheDocument();

        const fileTableRows = getAllFileTableRows('Data files');

        expect(fileTableRows).toHaveLength(2);

        expect(
          within(fileTableRows[1]).queryByRole('button', { name: 'Cancel' }),
        ).not.toBeInTheDocument();
      });
    });
  });

  describe('cancelling file import', () => {
    beforeEach(() => {
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testQueuedImportStatus,
      );
    });

    test('clicking cancel presents a cancellation modal', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        testImportedDataFile,
      ]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      expect(screen.getAllByRole('row')).toHaveLength(2);

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      const fileTableRow = within(fileTableRows[1]);

      await user.click(fileTableRow.getByRole('button', { name: 'Cancel' }));

      expect(
        await screen.findByText('Confirm cancellation of selected data file'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      expect(
        modal.getByText('Confirm cancellation of selected data file'),
      ).toBeInTheDocument();

      expect(
        modal.getByText(
          'This file upload will be cancelled and may then be removed.',
        ),
      ).toBeInTheDocument();

      expect(modal.getByRole('button', { name: 'Cancel' })).toBeInTheDocument();

      expect(
        modal.getByRole('button', { name: 'Confirm' }),
      ).toBeInTheDocument();
    });

    test('confirming the cancellation modal initiates cancellation and removes the Cancel button', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        testImportedDataFile,
      ]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      const fileTableRow = within(fileTableRows[1]);

      await user.click(fileTableRow.getByRole('button', { name: 'Cancel' }));

      expect(
        await screen.findByText('Confirm cancellation of selected data file'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));
      await user.click(modal.getByRole('button', { name: 'Confirm' }));

      await waitFor(() => {
        expect(releaseDataFileService.cancelImport).toHaveBeenCalledWith(
          'release-1',
          testImportedDataFile.id,
        );
      });

      expect(
        screen.queryByText('Confirm cancellation of selected data file'),
      ).not.toBeInTheDocument();

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(
        fileTableRow.queryByRole('button', { name: 'Cancel' }),
      ).not.toBeInTheDocument();
    });

    test('cancelling the cancellation modal calls off the import cancellation', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        testImportedDataFile,
      ]);

      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      const fileTableRow = within(fileTableRows[1]);

      await user.click(fileTableRow.getByRole('button', { name: 'Cancel' }));

      expect(
        await screen.findByText('Confirm cancellation of selected data file'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));
      await user.click(modal.getByRole('button', { name: 'Cancel' }));

      await waitFor(() => {
        expect(releaseDataFileService.cancelImport).not.toHaveBeenCalled();
      });

      expect(
        screen.queryByText('Confirm cancellation of selected data file'),
      ).not.toBeInTheDocument();

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
      expect(
        fileTableRow.getByRole('button', { name: 'Cancel' }),
      ).toBeInTheDocument();
    });

    test('show error message and close modal if cancellation fails', async () => {
      releaseDataFileService.cancelImport.mockRejectedValue(
        new Error('oh no!'),
      );
      releaseDataFileService.getDataFiles.mockResolvedValue([
        testImportedDataFile,
      ]);
      const { user } = renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
      );

      expect(
        await screen.findByText('Uploaded data files'),
      ).toBeInTheDocument();

      const fileTableRows = getAllFileTableRows('Data files');

      expect(fileTableRows).toHaveLength(2);

      const fileTableRow = within(fileTableRows[1]);

      await user.click(fileTableRow.getByRole('button', { name: 'Cancel' }));

      expect(
        await screen.findByText('Confirm cancellation of selected data file'),
      ).toBeInTheDocument();

      const modal = within(screen.getByRole('dialog'));

      await user.click(modal.getByRole('button', { name: 'Confirm' }));

      await waitFor(() => {
        expect(releaseDataFileService.cancelImport).toHaveBeenCalledWith(
          'release-1',
          testImportedDataFile.id,
        );
      });

      expect(
        screen.queryByText('Confirm cancellation of selected data file'),
      ).not.toBeInTheDocument();

      expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

      expect(
        fileTableRow.queryByRole('button', { name: 'Cancel' }),
      ).not.toBeInTheDocument();

      expect(screen.getByText('Cancellation failed')).toBeInTheDocument();
    });
  });

  describe('rollover review summary', () => {
    const rolloverRelease: ReleaseVersion = {
      ...testRelease,
      rolloverSourceReleaseLabel: 'Academic year 2023/24',
    };

    const replacementDataFile = {
      ...testDataFiles[0],
      id: 'data-replacement-1',
      hasValidReplacementPlan: true,
    } as ReplacementDataFile;

    const originalDataFile = {
      ...testDataFiles[0],
      replacedByDataFileId: replacementDataFile.id,
      replacedByDataFile: replacementDataFile,
    };

    beforeEach(() => {
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue({
        dataFilesNeedingReview: 1,
        dataBlocks: {
          awaitingDataFile: 0,
          dataFilesAwaited: 0,
          readyToValidate: 0,
        },
        footnotes: {
          awaitingDataFile: 0,
          dataFilesAwaited: 0,
          readyToValidate: 0,
        },
        checklist: {
          dataFilesNotUpdated: 1,
          dataBlocksNeedingReview: 0,
          footnotesNeedingReview: 0,
          allResolved: false,
        },
      });
      releaseDataFileService.getDataFileImportStatus.mockResolvedValue(
        testCompleteImportStatus,
      );
      releaseDataFileService.getDataFile.mockResolvedValue(replacementDataFile);
      dataReplacementService.getReplacementPlan.mockResolvedValue(
        testValidReplacementPlan,
      );
      dataReplacementService.replaceData.mockResolvedValue();
    });

    test('refetches the summary after confirming a replacement', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        originalDataFile,
        testDataFiles[1],
      ]);

      renderSection();

      const confirmButton = await screen.findByRole('button', {
        name: 'Confirm replacement for Test data 1',
      });

      expect(
        releaseVersionService.getRolloverReviewSummary,
      ).toHaveBeenCalledTimes(1);

      await userEvent.click(confirmButton);

      await waitFor(() => {
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalledTimes(2);
      });
    });

    test('shows the keep data unchanged button only for rolled-over data files still needing review', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], rolloverStatus: 'NeedsReview' },
        { ...testDataFiles[1], rolloverStatus: 'MappingConfirmed' },
      ]);

      renderSection();

      expect(
        await screen.findByRole('button', {
          name: 'Keep data unchanged for Test data 1',
        }),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('button', {
          name: 'Keep data unchanged for Test data 2',
        }),
      ).not.toBeInTheDocument();
    });

    test('keeping data unchanged confirms it and refetches the data files and summary', async () => {
      releaseDataFileService.getDataFiles.mockResolvedValue([
        { ...testDataFiles[0], rolloverStatus: 'NeedsReview' },
      ]);
      releaseDataFileService.confirmDataFileUnchanged.mockResolvedValue();

      renderSection();

      await userEvent.click(
        await screen.findByRole('button', {
          name: 'Keep data unchanged for Test data 1',
        }),
      );

      const modal = within(await screen.findByRole('dialog'));
      expect(
        modal.getByRole('heading', {
          name: 'Confirm this data set remains unchanged',
        }),
      ).toBeInTheDocument();

      expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(1);
      expect(
        releaseVersionService.getRolloverReviewSummary,
      ).toHaveBeenCalledTimes(1);

      await userEvent.click(modal.getByRole('button', { name: 'Confirm' }));

      await waitFor(() => {
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalledTimes(2);
      });
      expect(
        releaseDataFileService.confirmDataFileUnchanged,
      ).toHaveBeenCalledWith('release-1', 'data-1');
      expect(releaseDataFileService.getDataFiles).toHaveBeenCalledTimes(2);
    });

    test('refetches the summary after confirming all valid replacements', async () => {
      const replacementDataFile2 = {
        ...testDataFiles[1],
        id: 'data-replacement-2',
        hasValidReplacementPlan: true,
      } as ReplacementDataFile;

      releaseDataFileService.getDataFiles.mockResolvedValue([
        originalDataFile,
        {
          ...testDataFiles[1],
          replacedByDataFileId: replacementDataFile2.id,
          replacedByDataFile: replacementDataFile2,
        },
      ]);

      renderSection();

      const confirmAllButton = await screen.findByRole('button', {
        name: 'Confirm all valid replacements',
      });

      expect(
        releaseVersionService.getRolloverReviewSummary,
      ).toHaveBeenCalledTimes(1);

      await userEvent.click(confirmAllButton);

      await waitFor(() => {
        expect(
          releaseVersionService.getRolloverReviewSummary,
        ).toHaveBeenCalledTimes(2);
      });
    });

    function renderSection() {
      renderWithTestConfig(
        <MemoryRouter>
          <ReleaseDataUploadsSection
            publicationId="publication-1"
            releaseVersionId="release-1"
            canUpdateRelease
          />
        </MemoryRouter>,
        testBauUser,
        rolloverRelease,
      );
    }
  });

  function getAllFileTableRows(caption: string) {
    const table = screen.getByRole('table', { name: caption });

    return within(table).getAllByRole('row');
  }

  function renderWithTestConfig(
    children: React.ReactNode,
    user: User = testBauUser,
    releaseVersion: ReleaseVersion = testRelease,
  ) {
    const defaultTestConfig = {
      appInsightsKey: '',
      publicAppUrl: 'http://localhost',
      publicApiUrl: 'http://public-api',
      publicApiDocsUrl: 'http://public-api-docs',
      enableReleaseRollover: false,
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
    return render(
      <AuthContextTestProvider user={user}>
        <ReleaseVersionContextProvider releaseVersion={releaseVersion}>
          <TestConfigContextProvider config={defaultTestConfig}>
            {children}
          </TestConfigContextProvider>
        </ReleaseVersionContextProvider>
      </AuthContextTestProvider>,
    );
  }
});
