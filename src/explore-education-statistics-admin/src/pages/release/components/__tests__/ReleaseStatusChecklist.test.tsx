import ReleaseStatusChecklist from '@admin/pages/release/components/ReleaseStatusChecklist';
import { testRelease } from '@admin/pages/release/__data__/testRelease';
import _releaseVersionService, {
  ReleaseVersion,
  ReleaseVersionChecklist,
  RolloverReviewSummary,
} from '@admin/services/releaseVersionService';
import { AuthContextTestProvider, User } from '@admin/contexts/AuthContext';
import { GlobalPermissions } from '@admin/services/authService';
import { screen, within } from '@testing-library/react';
import React from 'react';
import { MemoryRouter } from 'react-router';
import render from '@common-test/render';

jest.mock('@admin/services/releaseVersionService');
const releaseVersionService = jest.mocked(_releaseVersionService);

describe('ReleaseStatusChecklist', () => {
  const testChecklist: ReleaseVersionChecklist = {
    valid: false,
    warnings: [],
    errors: [
      { code: 'DataFileImportsMustBeCompleted' },
      { code: 'DataFileReplacementsMustBeCompleted' },
      { code: 'PublicDataGuidanceRequired' },
      { code: 'ReleaseNoteRequired' },
      { code: 'SummarySectionContainsEmptyHtmlBlock' },
      { code: 'EmptyContentSectionExists' },
      { code: 'GenericSectionsContainEmptyHtmlBlock' },
      { code: 'RelatedDashboardsSectionContainsEmptyHtmlBlock' },
      { code: 'ReleaseMustContainKeyStatOrNonEmptyHeadlineBlock' },
      { code: 'WarningSectionContainsEmptyHtmlBlock' },
      { code: 'PublicApiDataSetImportsMustBeCompleted' },
      { code: 'PublicApiDataSetCancellationsMustBeResolved' },
      { code: 'PublicApiDataSetFailuresMustBeResolved' },
      { code: 'PublicApiDataSetMappingsMustBeCompleted' },
    ],
  };

  test('renders correctly with errors', async () => {
    const bauUser: User = {
      id: 'user-id',
      name: 'BAU',
      permissions: {
        isBauUser: true,
      } as GlobalPermissions,
    };

    releaseVersionService.getReleaseVersionChecklist.mockResolvedValue(
      testChecklist,
    );

    render(
      <AuthContextTestProvider user={bauUser}>
        <MemoryRouter>
          <ReleaseStatusChecklist releaseVersion={testRelease} />
        </MemoryRouter>
      </AuthContextTestProvider>,
    );

    expect(await screen.findByText('Errors')).toBeInTheDocument();

    expect(
      screen.queryByRole('heading', { name: 'All checks passed' }),
    ).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Errors' })).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Warnings' }),
    ).not.toBeInTheDocument();

    expect(screen.getByText('14 issues')).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'All data imports must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#data-uploads',
    );

    expect(
      screen.getByRole('link', {
        name: 'All data file replacements must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#data-uploads',
    );

    expect(
      screen.getByRole('link', {
        name: 'All summary information must be completed on the data guidance page',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#data-guidance',
    );

    expect(
      screen.getByRole('link', {
        name: 'A public release note for this amendment is required, add this near the top of the content page',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release content should not contain an empty summary section',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release content should not contain any empty sections',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release content should not contain empty text blocks',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release content should not contain an empty related dashboards section',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release must contain a key statistic or a non-empty headline text block',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Release content should not contain an empty warning section. Please either add the required warning text or remove the warning block entirely',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'All public API data set processing must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All cancelled public API data sets must be removed or completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All failed public API data sets must be retried or removed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All public API data set mappings must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );
  });

  test('renders api data set links for non-BAU users too', async () => {
    const nonBauUser: User = {
      id: 'user-id',
      name: 'Standard User',
      permissions: {
        isBauUser: false,
      } as GlobalPermissions,
    };

    const testChecklistWithMissingUpdatedApiDataSet = {
      ...testChecklist,
      warnings: [{ code: 'MissingUpdatedApiDataSet' }],
    } as ReleaseVersionChecklist;

    releaseVersionService.getReleaseVersionChecklist.mockResolvedValue(
      testChecklistWithMissingUpdatedApiDataSet,
    );

    render(
      <AuthContextTestProvider user={nonBauUser}>
        <MemoryRouter>
          <ReleaseStatusChecklist releaseVersion={testRelease} />
        </MemoryRouter>
      </AuthContextTestProvider>,
    );

    expect(await screen.findByText('Errors')).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'All public API data set processing must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All cancelled public API data sets must be removed or completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All failed public API data sets must be retried or removed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'All public API data set mappings must be completed',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'Public API data sets associated with this publication have not been updated as part of this release. This may create breaking changes and be confusing for end users. Please set up new versions of API data sets where appropriate',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );
  });

  test('renders correctly with warnings', async () => {
    const testChecklistWithWarnings: ReleaseVersionChecklist = {
      valid: true,
      warnings: [
        { code: 'NoMethodology' },
        {
          code: 'MethodologyNotApproved',
          methodologyId: 'methodology-1',
        },
        {
          code: 'MethodologyNotApproved',
          methodologyId: 'methodology-2',
        },
        { code: 'NoNextReleaseDate' },
        { code: 'NoFootnotesOnSubjects', totalSubjects: 3 },
        { code: 'NoFeaturedTables' },
        { code: 'NoDataFiles' },
        { code: 'NoPublicPreReleaseAccessList' },
        { code: 'UnresolvedComments' },
        { code: 'MissingUpdatedApiDataSet' },
        { code: 'ReleaseSummarySectionContainsHtmlBlock' },
      ],
      errors: [],
    };

    releaseVersionService.getReleaseVersionChecklist.mockResolvedValue(
      testChecklistWithWarnings,
    );

    const bauUser: User = {
      id: 'user-id',
      name: 'BAU',
      permissions: {
        isBauUser: true,
      } as GlobalPermissions,
    };

    render(
      <AuthContextTestProvider user={bauUser}>
        <MemoryRouter>
          <ReleaseStatusChecklist releaseVersion={testRelease} />
        </MemoryRouter>
      </AuthContextTestProvider>,
    );

    expect(await screen.findByText('Warnings')).toBeInTheDocument();

    expect(
      screen.queryByRole('heading', { name: 'All checks passed' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Errors' }),
    ).not.toBeInTheDocument();
    expect(
      screen.getByRole('heading', { name: 'Warnings' }),
    ).toBeInTheDocument();

    expect(screen.getByText('11 things')).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'An in-EES methodology page has not been linked to this publication',
      }),
    ).toHaveAttribute('href', '/publication/publication-1/methodologies');

    expect(
      screen.getAllByRole('link', {
        name: 'A methodology for this publication is not yet approved',
      })[0],
    ).toHaveAttribute('href', '/methodology/methodology-1/status');

    expect(
      screen.getAllByRole('link', {
        name: 'A methodology for this publication is not yet approved',
      })[1],
    ).toHaveAttribute('href', '/methodology/methodology-2/status');

    expect(
      screen.getByRole('link', {
        name: 'No next expected release date has been added',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/status',
    );

    expect(
      screen.getByRole('link', {
        name: "3 data files don't have any footnotes",
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/footnotes',
    );

    expect(
      screen.getByRole('link', {
        name: 'No data blocks have been saved as featured tables',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data-blocks',
    );

    expect(
      screen.getByRole('link', {
        name: 'No data files uploaded',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#data-uploads',
    );

    expect(
      screen.getByRole('link', {
        name: 'A public pre-release access list has not been created',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/prerelease-access#preReleaseAccess-publicList',
    );

    expect(
      screen.getByRole('link', {
        name: 'The content has unresolved comments',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );

    expect(
      screen.getByRole('link', {
        name: 'Public API data sets associated with this publication have not been updated as part of this release. This may create breaking changes and be confusing for end users. Please set up new versions of API data sets where appropriate',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/data#api-data-sets',
    );

    expect(
      screen.getByRole('link', {
        name: 'A summary text block has been added, note that this functionality will be removed as part of the release page redesign (although legacy support for published releases will be in place)',
      }),
    ).toHaveAttribute(
      'href',
      '/publication/publication-1/release/release-1/content',
    );
  });

  test('renders correctly with both warnings and errors', async () => {
    const testChecklistWithErrorsAndWarnings: ReleaseVersionChecklist = {
      valid: true,
      warnings: [{ code: 'NoMethodology' }],
      errors: [{ code: 'PublicDataGuidanceRequired' }],
    };

    releaseVersionService.getReleaseVersionChecklist.mockResolvedValue(
      testChecklistWithErrorsAndWarnings,
    );

    render(
      <MemoryRouter>
        <ReleaseStatusChecklist releaseVersion={testRelease} />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Errors')).toBeInTheDocument();

    expect(
      screen.queryByRole('heading', { name: 'All checks passed' }),
    ).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Errors' })).toBeInTheDocument();
    expect(
      screen.getByRole('heading', { name: 'Warnings' }),
    ).toBeInTheDocument();

    expect(screen.getByText('1 issue')).toBeInTheDocument();
    expect(screen.getByText('1 thing')).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'All summary information must be completed on the data guidance page',
      }),
    ).toBeInTheDocument();

    expect(
      screen.getByRole('link', {
        name: 'An in-EES methodology page has not been linked to this publication',
      }),
    ).toBeInTheDocument();
  });

  test('renders correctly with no warnings or errors', async () => {
    const testChecklistWithNoErrorsOrWarnings: ReleaseVersionChecklist = {
      valid: true,
      warnings: [],
      errors: [],
    };

    releaseVersionService.getReleaseVersionChecklist.mockResolvedValue(
      testChecklistWithNoErrorsOrWarnings,
    );

    render(
      <MemoryRouter>
        <ReleaseStatusChecklist releaseVersion={testRelease} />
      </MemoryRouter>,
    );

    expect(await screen.findByText('All checks passed')).toBeInTheDocument();

    expect(
      screen.getByRole('heading', { name: 'All checks passed' }),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Errors' }),
    ).not.toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Warnings' }),
    ).not.toBeInTheDocument();
  });

  describe('rollover', () => {
    const rolloverRelease: ReleaseVersion = {
      ...testRelease,
      rolloverSourceReleaseLabel: 'Academic year 2024/25',
    };

    const noDependents = {
      awaitingDataFile: 0,
      dataFilesAwaited: 0,
      readyToValidate: 0,
    };

    function rolloverSummary(
      checklist: RolloverReviewSummary['checklist'],
    ): RolloverReviewSummary {
      return {
        dataFilesNeedingReview: 0,
        dataBlocks: noDependents,
        footnotes: noDependents,
        checklist,
      };
    }

    test('shows what is left in the action required box, and keeps the rollover errors out of the errors list', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: false,
        warnings: [],
        errors: [
          { code: 'EmptyContentSectionExists' },
          { code: 'RolloverDataFilesRequireReview' },
          { code: 'RolloverDataBlocksRequireReview' },
          { code: 'RolloverFootnotesRequireReview' },
        ],
      });
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue(
        rolloverSummary({
          dataFilesNotUpdated: 2,
          dataBlocksNeedingReview: 1,
          footnotesNeedingReview: 3,
          allResolved: false,
        }),
      );

      renderChecklist(rolloverRelease);

      const box = within(await screen.findByTestId('rollover-action-banner'));

      expect(
        box.getByRole('heading', {
          name: 'Action required for creating a release rollover from Academic year 2024/25',
        }),
      ).toBeInTheDocument();

      const bullets = box.getAllByRole('listitem');
      expect(bullets).toHaveLength(3);

      expect(
        box.getByRole('link', {
          name: '2 unchanged data files copied from Academic year 2024/25, please replace with latest data',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data#data-uploads',
      );
      expect(
        box.getByRole('link', {
          name: '1 data block requires validating, update to include latest data, confirm as unchanged or delete',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/data-blocks',
      );
      expect(
        box.getByRole('link', {
          name: '3 footnotes require validating, please confirm as unchanged, edit or delete',
        }),
      ).toHaveAttribute(
        'href',
        '/publication/publication-1/release/release-1/footnotes',
      );
      const errors = within(screen.getByTestId('releaseChecklist-errors'));
      expect(errors.getByText('1 issue')).toBeInTheDocument();
      expect(
        errors.getByText(/, as well as the rollover actions above\.$/),
      ).toBeInTheDocument();
      expect(
        errors.getByRole('link', {
          name: 'Release content should not contain any empty sections',
        }),
      ).toBeInTheDocument();
      expect(
        errors.queryByText('RolloverDataFilesRequireReview'),
      ).not.toBeInTheDocument();

      expect(
        screen.queryByRole('heading', { name: 'All checks passed' }),
      ).not.toBeInTheDocument();
    });

    test('only lists the categories with something left', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: false,
        warnings: [],
        errors: [
          { code: 'RolloverDataFilesRequireReview' },
          { code: 'RolloverFootnotesRequireReview' },
        ],
      });
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue(
        rolloverSummary({
          dataFilesNotUpdated: 0,
          dataBlocksNeedingReview: 0,
          footnotesNeedingReview: 2,
          allResolved: false,
        }),
      );

      renderChecklist(rolloverRelease);

      const box = within(await screen.findByTestId('rollover-action-banner'));

      expect(box.getAllByRole('listitem')).toHaveLength(1);
      expect(
        box.getByRole('link', {
          name: '2 footnotes require validating, please confirm as unchanged, edit or delete',
        }),
      ).toBeInTheDocument();

      expect(
        screen.queryByTestId('releaseChecklist-errors'),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByRole('heading', { name: 'All checks passed' }),
      ).not.toBeInTheDocument();
    });

    test('keeps the box, in its completed form, once everything is resolved', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: true,
        warnings: [],
        errors: [],
      });
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue(
        rolloverSummary({
          dataFilesNotUpdated: 0,
          dataBlocksNeedingReview: 0,
          footnotesNeedingReview: 0,
          allResolved: true,
        }),
      );

      renderChecklist(rolloverRelease);

      const box = within(
        await screen.findByTestId('rollover-checklist-resolved'),
      );

      expect(
        box.getByRole('heading', {
          name: 'Actions successfully completed for this release rollover from Academic year 2024/25',
        }),
      ).toBeInTheDocument();
      expect(
        box.getAllByRole('listitem').map(item => item.textContent),
      ).toEqual([
        'Data files updated',
        'Data blocks updated',
        'Footnotes confirmed',
      ]);

      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
      expect(
        screen.getByRole('heading', { name: 'All checks passed' }),
      ).toBeInTheDocument();
    });

    test('does not mention the rollover actions in the errors when none are left', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: false,
        warnings: [],
        errors: [{ code: 'EmptyContentSectionExists' }],
      });
      releaseVersionService.getRolloverReviewSummary.mockResolvedValue(
        rolloverSummary({
          dataFilesNotUpdated: 0,
          dataBlocksNeedingReview: 0,
          footnotesNeedingReview: 0,
          allResolved: true,
        }),
      );

      renderChecklist(rolloverRelease);

      const errors = within(
        await screen.findByTestId('releaseChecklist-errors'),
      );
      expect(
        errors.getByText(
          /that must be resolved before this release can be published\.$/,
        ),
      ).toBeInTheDocument();
      expect(
        errors.queryByText(/rollover actions above/),
      ).not.toBeInTheDocument();
    });

    test('shows a warning if the rollover actions cannot be loaded', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: false,
        warnings: [],
        errors: [{ code: 'RolloverDataFilesRequireReview' }],
      });
      releaseVersionService.getRolloverReviewSummary.mockRejectedValue(
        new Error('Something went wrong'),
      );

      renderChecklist(rolloverRelease);

      expect(
        await screen.findByText('Could not load release rollover actions'),
      ).toBeInTheDocument();
      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
    });

    test('shows no rollover box for a release that is not a rollover', async () => {
      releaseVersionService.getReleaseVersionChecklist.mockResolvedValue({
        valid: true,
        warnings: [],
        errors: [],
      });

      renderChecklist(testRelease);

      expect(await screen.findByText('All checks passed')).toBeInTheDocument();

      expect(
        releaseVersionService.getRolloverReviewSummary,
      ).not.toHaveBeenCalled();
      expect(
        screen.queryByTestId('rollover-action-banner'),
      ).not.toBeInTheDocument();
      expect(
        screen.queryByTestId('rollover-checklist-resolved'),
      ).not.toBeInTheDocument();
    });

    function renderChecklist(releaseVersion: ReleaseVersion) {
      render(
        <MemoryRouter>
          <ReleaseStatusChecklist releaseVersion={releaseVersion} />
        </MemoryRouter>,
      );
    }
  });
});
