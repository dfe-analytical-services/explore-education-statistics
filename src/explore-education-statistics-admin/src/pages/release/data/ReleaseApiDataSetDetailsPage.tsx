import Link from '@admin/components/Link';
import { useConfig } from '@admin/contexts/ConfigContext';
import ApiDataSetVersionSummaryList from '@admin/pages/release/data/components/ApiDataSetVersionSummaryList';
import DeleteDraftVersionButton from '@admin/pages/release/data/components/DeleteDraftVersionButton';
import ApiDataSetCreateModal from '@admin/pages/release/data/components/ApiDataSetCreateModal';
import ApiDataSetFinaliseBanner from '@admin/pages/release/data/components/ApiDataSetFinaliseBanner';
import { useReleaseVersionContext } from '@admin/pages/release/contexts/ReleaseVersionContext';
import apiDataSetQueries from '@admin/queries/apiDataSetQueries';
import {
  releaseApiDataSetChangelogRoute,
  releaseApiDataSetFiltersMappingRoute,
  releaseApiDataSetIndicatorsMappingRoute,
  releaseApiDataSetLocationsMappingRoute,
  releaseApiDataSetPreviewRoute,
  releaseApiDataSetPreviewTokenLogRoute,
  releaseApiDataSetsRoute,
  releaseApiDataSetVersionHistoryRoute,
  releaseDataFileReplaceRoute,
  ReleaseDataSetRouteParams,
} from '@admin/routes/releaseRoutes';
import {
  ApiDataSet,
  DataSetDraftVersionStatus,
  DataSetStatus,
} from '@admin/services/apiDataSetService';
import apiDataSetVersionService, {
  FiltersMapping,
  IndicatorsMapping,
  LocationsMapping,
} from '@admin/services/apiDataSetVersionService';
import PlainTextContent from '@common/components/PlainTextContent';
import LoadingSpinner from '@common/components/LoadingSpinner';
import SummaryCard from '@common/components/SummaryCard';
import SummaryList from '@common/components/SummaryList';
import SummaryListItem from '@common/components/SummaryListItem';
import NotificationBanner from '@common/components/NotificationBanner';
import Tag, { TagProps } from '@common/components/Tag';
import TaskList from '@common/components/TaskList';
import { useQuery } from '@tanstack/react-query';
import React, { useEffect, useMemo, useState } from 'react';
import { generatePath, useNavigate, useParams } from 'react-router';
import isPatchVersion from '@common/utils/isPatchVersion';
import InsetText from '@common/components/InsetText';
import WarningMessage from '@common/components/WarningMessage';
import FormCheckbox from '@common/components/form/FormCheckbox';
import shouldShowDraftActions from '@admin/pages/release/data/utils/shouldShowDraftActions';
import ApiDataSetMappingTaskListItem from '@admin/pages/release/data/components/ApiDataSetMappingTaskListItem';
import ApiDataSetVersionComparison, {
  ApiDataSetVersionChanges,
} from '@admin/pages/release/data/components/ApiDataSetVersionComparison';
import {
  getFilterChanges,
  getIndicatorChanges,
  getLocationChanges,
  getRemovedGeographicLevels,
} from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import apiDataSetVersionQueries from '@admin/queries/apiDataSetVersionQueries';
import ModalConfirm from '@common/components/ModalConfirm';
import ButtonText from '@common/components/ButtonText';
import { useAuthContext } from '@admin/contexts/AuthContext';
import logger from '@common/services/logger';

export type DataSetFinalisingStatus = 'finalising' | 'finalised' | undefined;

// Draft version statuses where the mappings are
// available to compare against the live version.
const comparableDraftStatuses: DataSetDraftVersionStatus[] = [
  'Mapping',
  'Finalising',
  'Draft',
];

export default function ReleaseApiDataSetDetailsPage() {
  const { dataSetId } =
    useParams<ReleaseDataSetRouteParams>() as ReleaseDataSetRouteParams;
  const navigate = useNavigate();
  const { publicAppUrl } = useConfig();
  const { releaseVersion } = useReleaseVersionContext();
  const { user } = useAuthContext();

  const [finalisingStatus, setFinalisingStatus] =
    useState<DataSetFinalisingStatus>(undefined);
  const [majorChangesAcknowledged, setMajorChangesAcknowledged] =
    useState(false);

  const {
    data: dataSet,
    isLoading,
    refetch,
  } = useQuery({
    ...apiDataSetQueries.get(dataSetId),
    refetchInterval: query => {
      return query.state.data?.draftVersion?.status === 'Processing' ||
        finalisingStatus === 'finalising'
        ? 3000
        : false;
    },
  });

  useEffect(() => {
    if (
      finalisingStatus === 'finalising' &&
      dataSet?.draftVersion?.status !== 'Mapping' &&
      dataSet?.draftVersion?.status !== 'Finalising'
    ) {
      setFinalisingStatus('finalised');
    }
  }, [finalisingStatus, dataSet?.draftVersion?.status, setFinalisingStatus]);

  const showComparison =
    !!dataSet?.latestLiveVersion &&
    !!dataSet?.draftVersion?.mappingStatus &&
    comparableDraftStatuses.includes(dataSet.draftVersion.status);

  const draftVersionId = dataSet?.draftVersion?.id ?? '';

  const { data: locationsMapping, isLoading: isLoadingLocationsMapping } =
    useQuery({
      ...apiDataSetVersionQueries.getLocationsMapping(draftVersionId),
      enabled: showComparison,
    });
  const { data: filtersMapping, isLoading: isLoadingFiltersMapping } = useQuery(
    {
      ...apiDataSetVersionQueries.getFiltersMapping(draftVersionId),
      enabled: showComparison,
    },
  );
  const { data: indicatorsMapping, isLoading: isLoadingIndicatorsMapping } =
    useQuery({
      ...apiDataSetVersionQueries.getIndicatorsMapping(draftVersionId),
      enabled: showComparison,
    });

  const isLoadingMappings =
    showComparison &&
    (isLoadingLocationsMapping ||
      isLoadingFiltersMapping ||
      isLoadingIndicatorsMapping);

  const versionChanges = useMemo(
    () =>
      getVersionChanges({
        dataSet,
        filtersMapping,
        indicatorsMapping,
        locationsMapping,
      }),
    [dataSet, filtersMapping, indicatorsMapping, locationsMapping],
  );

  const isPatch = isPatchVersion(dataSet?.draftVersion?.version);

  const handleFinalise = async () => {
    if (dataSet?.draftVersion) {
      setFinalisingStatus('finalising');
      await apiDataSetVersionService.completeVersion({
        dataSetVersionId: dataSet.draftVersion.id,
        allowMajorVersionUpdate: majorChangesAcknowledged,
      });
    }
  };

  const handleUnfinalise = async () => {
    if (dataSet?.draftVersion) {
      await apiDataSetVersionService.unfinaliseVersion(dataSet.draftVersion.id);
      setFinalisingStatus(undefined);
      await refetch();
    }
  };

  const columnSizeClassName =
    dataSet?.latestLiveVersion && dataSet?.draftVersion
      ? 'govuk-grid-column-one-half-from-desktop'
      : 'govuk-grid-column-two-thirds-from-desktop';

  const canUpdateRelease = releaseVersion.approvalStatus !== 'Approved';

  const showDraftVersionActions = shouldShowDraftActions(
    isPatch,
    canUpdateRelease,
    dataSet,
  );

  const unfinaliseAction =
    canUpdateRelease &&
    dataSet?.draftVersion?.status === 'Draft' &&
    dataSet.draftVersion.version !== '1.0' ? (
      <ModalConfirm
        title="Unfinalise this data set version"
        confirmText="Unfinalise data set version"
        triggerButton={
          <ButtonText>Unfinalise this data set version</ButtonText>
        }
        onConfirm={handleUnfinalise}
      >
        <p>
          Unfinalising this data set version will return it to the mapping step
          and allow you to edit its mappings again.
        </p>
        <p>
          The data set preview will be unavailable until the version is
          finalised again.
        </p>
      </ModalConfirm>
    ) : null;

  const draftVersionActions =
    dataSet?.draftVersion && showDraftVersionActions ? (
      <ul className="govuk-list">
        {dataSet.draftVersion.status === 'Draft' && (
          <>
            {dataSet.draftVersion.version !== '1.0' && (
              <li>
                <Link
                  to={generatePath(releaseApiDataSetChangelogRoute.fullPath, {
                    publicationId: releaseVersion.publicationId,
                    releaseVersionId: releaseVersion.id,
                    dataSetId,
                    dataSetVersionId: dataSet.draftVersion.id,
                  })}
                >
                  View changelog and guidance notes
                </Link>
              </li>
            )}
            <li>
              <Link
                to={generatePath(releaseApiDataSetPreviewRoute.fullPath, {
                  publicationId: releaseVersion.publicationId,
                  releaseVersionId: releaseVersion.id,
                  dataSetId,
                })}
              >
                Preview API data set
              </Link>
            </li>
            <li>
              <Link
                to={generatePath(
                  releaseApiDataSetPreviewTokenLogRoute.fullPath,
                  {
                    publicationId: releaseVersion.publicationId,
                    releaseVersionId: releaseVersion.id,
                    dataSetId,
                  },
                )}
              >
                View preview token log
              </Link>
            </li>
          </>
        )}
        {user?.permissions.canManagePublicApiDataSets && (
          <>
            {unfinaliseAction && <li>{unfinaliseAction}</li>}
            {canUpdateRelease &&
              !isPatch &&
              dataSet?.draftVersion?.status !== 'Finalising' && (
                <li>
                  <DeleteDraftVersionButton
                    dataSet={dataSet}
                    dataSetVersion={dataSet.draftVersion}
                    onDeleted={() =>
                      navigate(
                        generatePath(releaseApiDataSetsRoute.fullPath, {
                          publicationId: releaseVersion.publicationId,
                          releaseVersionId: releaseVersion.id,
                        }),
                      )
                    }
                  >
                    Remove draft version
                  </DeleteDraftVersionButton>
                </li>
              )}
          </>
        )}
      </ul>
    ) : undefined;

  const draftVersionSummary = dataSet?.draftVersion ? (
    <ApiDataSetVersionSummaryList
      dataSetVersion={dataSet.draftVersion}
      id="draft-version-summary"
      publicationId={releaseVersion.publicationId}
      collapsibleButtonHiddenText="for draft version"
      actions={draftVersionActions}
    />
  ) : null;

  const liveDataSetUrl = dataSet?.latestLiveVersion
    ? `${publicAppUrl}/data-catalogue/data-set/${dataSet.latestLiveVersion.file.id}`
    : '';

  const liveVersionActions = dataSet?.latestLiveVersion ? (
    <ul className="govuk-list">
      <li>
        <a href={liveDataSetUrl} target="_blank" rel="noopener noreferrer">
          View live data set (opens in new tab)
        </a>
      </li>
      {dataSet.latestLiveVersion.version !== '1.0' && (
        <li>
          <Link
            to={generatePath(releaseApiDataSetChangelogRoute.fullPath, {
              publicationId: releaseVersion.publicationId,
              releaseVersionId: dataSet.latestLiveVersion.releaseVersion.id,
              dataSetId,
              dataSetVersionId: dataSet.latestLiveVersion.id,
            })}
          >
            View changelog and guidance notes
          </Link>
        </li>
      )}
      {dataSet.latestLiveVersion.version !== '1.0' && (
        <li>
          <Link
            to={generatePath(releaseApiDataSetVersionHistoryRoute.fullPath, {
              publicationId: releaseVersion.publicationId,
              releaseVersionId: dataSet.latestLiveVersion.releaseVersion.id,
              dataSetId,
            })}
          >
            View version history
          </Link>
        </li>
      )}
    </ul>
  ) : undefined;

  const liveVersionSummary = dataSet?.latestLiveVersion ? (
    <ApiDataSetVersionSummaryList
      dataSetVersion={dataSet.latestLiveVersion}
      id="live-version-summary"
      publicationId={releaseVersion.publicationId}
      collapsibleButtonHiddenText="for latest live version"
      actions={liveVersionActions}
    />
  ) : null;

  const mappingRouteParams = {
    publicationId: releaseVersion.publicationId,
    releaseVersionId: releaseVersion.id,
    dataSetId,
  };

  const mappingRoutes = {
    locations: generatePath(
      releaseApiDataSetLocationsMappingRoute.fullPath,
      mappingRouteParams,
    ),
    filters: generatePath(
      releaseApiDataSetFiltersMappingRoute.fullPath,
      mappingRouteParams,
    ),
    indicators: generatePath(
      releaseApiDataSetIndicatorsMappingRoute.fullPath,
      mappingRouteParams,
    ),
  };

  const mappingComplete =
    dataSet?.draftVersion?.mappingStatus &&
    dataSet.draftVersion.mappingStatus.filtersComplete &&
    dataSet.draftVersion.mappingStatus.locationsComplete &&
    dataSet.draftVersion.mappingStatus.indicatorsComplete;

  const hasMajorPatchChanges =
    isPatch && !!dataSet?.draftVersion?.mappingStatus?.isMajorVersionUpdate;

  // A patch version with major changes can only have been finalised
  // if a BAU user has overridden the block on major changes.
  const majorPatchVersionOverridden =
    hasMajorPatchChanges &&
    (finalisingStatus === 'finalising' ||
      dataSet?.draftVersion?.status === 'Finalising' ||
      dataSet?.draftVersion?.status === 'Draft');

  const majorVersionOverrideRequired =
    hasMajorPatchChanges && !majorPatchVersionOverridden;

  const mappingActionsRequired =
    !!dataSet?.draftVersion?.mappingStatus && !mappingComplete;

  // Only BAU users can override the block on major changes in a patch version,
  // and only once mapping has been completed.
  const canOverrideMajorVersion =
    majorVersionOverrideRequired &&
    !mappingActionsRequired &&
    !!user?.permissions.isBauUser;

  const majorVersionRejected =
    majorVersionOverrideRequired && !canOverrideMajorVersion;

  const sectionsRequiringAction = dataSet?.draftVersion?.mappingStatus
    ? [
        dataSet.draftVersion.mappingStatus.locationsComplete,
        dataSet.draftVersion.mappingStatus.filtersComplete,
        dataSet.draftVersion.mappingStatus.indicatorsComplete,
      ].filter(complete => !complete).length
    : 0;

  const showDraftVersionTasks =
    finalisingStatus !== 'finalising' &&
    dataSet?.draftVersion?.mappingStatus &&
    (dataSet?.draftVersion?.status === 'Draft' ||
      dataSet?.draftVersion?.status === 'Mapping');

  const readyToFinalise =
    !!mappingComplete && dataSet?.draftVersion?.status === 'Mapping';

  const replaceRouteParams = dataSet?.draftVersion?.originalFileId
    ? {
        publicationId: releaseVersion.publicationId,
        releaseVersionId: dataSet?.draftVersion?.releaseVersion.id,
        fileId: dataSet?.draftVersion?.originalFileId as string,
      }
    : undefined;
  const replaceTabRoute = replaceRouteParams
    ? `${generatePath(
        releaseDataFileReplaceRoute.fullPath,
        replaceRouteParams,
      )}`
    : '';

  const majorVersionErrorSummary = (
    <InsetText variant="error">
      <h2 className="govuk-error-summary__title" id="error-summary-title">
        {mappingActionsRequired
          ? 'This API data set can not be published until mapping has been completed.'
          : 'This API data set can not be published because it has major changes that are not allowed.'}
      </h2>
      <div className="govuk-error-summary__body">
        <ul className="govuk-list govuk-error-summary__list">
          <li>
            {mappingActionsRequired
              ? 'The data file uploaded has not been able to be fully auto mapped and as a result has incomplete location, filter or indicator manual mapping.'
              : 'The data file uploaded has resulted in a major version update which is not allowed in release amendments. Major version type changes can only be made as part of new releases.'}
          </li>
          <li>
            Please select a mapping configuration that does not result in a
            major version.
          </li>
          <li>
            Alternatively{' '}
            <Link to={replaceTabRoute} data-testid="cancel-replacement-link">
              {' '}
              cancel the ongoing replacement
            </Link>{' '}
            and upload a new data file which does not result in a major version
            update.
          </li>
          <li>For further guidance, contact the EES team.</li>
        </ul>
      </div>
    </InsetText>
  );

  const majorVersionOverrideWarning = (
    <WarningMessage testId="major-version-override-warning">
      This data file has resulted in a major version update which is not
      normally allowed in release amendments. As a Super User you can override
      this, but this patch version will contain breaking changes for users of
      this API data set.
    </WarningMessage>
  );

  const majorVersionOverriddenWarning = (
    <WarningMessage testId="major-version-overridden-warning">
      This patch version contains major changes which have been approved by a
      Super User. These are breaking changes for users of this API data set.
    </WarningMessage>
  );

  const majorChangesAcknowledgement = (
    <div className="govuk-checkboxes govuk-checkboxes--small govuk-!-margin-bottom-6">
      <FormCheckbox
        id="majorChangesAcknowledged"
        name="majorChangesAcknowledged"
        label="I understand this patch version contains major (breaking) changes"
        checked={majorChangesAcknowledged}
        onChange={event => setMajorChangesAcknowledged(event.target.checked)}
      />
    </div>
  );

  const contactEesTeamText = (
    <>
      Please contact the EES team for support at{' '}
      <a href="mailto:explore.statistics@education.gov.uk">
        explore.statistics@education.gov.uk
      </a>
      .
    </>
  );

  const standardUserMappingActionsRequiredBanner = (
    <NotificationBanner
      fullWidthContent
      heading="Draft API data set version requires action"
      title="Action required"
    >
      <p>
        This API data set version has mapping actions that need to be completed
        before it can be published, but you do not have the required role to
        resolve this. {contactEesTeamText}
      </p>
    </NotificationBanner>
  );

  const standardUserFinaliseRequiredBanner = (
    <NotificationBanner
      fullWidthContent
      heading="Draft API data set version is ready to be finalised"
      title="Action required"
    >
      <p>
        This API data set version is ready to be finalised, but you do not have
        the required role to do this. {contactEesTeamText}
      </p>
    </NotificationBanner>
  );

  const finaliseSection = (() => {
    if (majorVersionRejected) {
      return majorVersionErrorSummary;
    }

    if (user?.permissions.canManagePublicApiDataSets) {
      return (
        mappingComplete &&
        dataSet?.draftVersion && (
          <>
            {canOverrideMajorVersion && majorVersionOverrideWarning}
            {majorPatchVersionOverridden && majorVersionOverriddenWarning}
            <ApiDataSetFinaliseBanner
              dataSetId={dataSetId}
              dataSetVersionId={dataSet.draftVersion.id}
              draftVersionStatus={dataSet.draftVersion.status}
              finalisingStatus={finalisingStatus}
              publicationId={releaseVersion.publicationId}
              releaseVersionId={releaseVersion.id}
              finaliseAcknowledgement={
                canOverrideMajorVersion
                  ? majorChangesAcknowledgement
                  : undefined
              }
              finaliseDisabled={
                canOverrideMajorVersion && !majorChangesAcknowledged
              }
              onFinalise={handleFinalise}
            />
          </>
        )
      );
    }

    return (
      <>
        {majorPatchVersionOverridden && majorVersionOverriddenWarning}
        {mappingActionsRequired && standardUserMappingActionsRequiredBanner}
        {readyToFinalise && standardUserFinaliseRequiredBanner}
      </>
    );
  })();

  return (
    <>
      <Link
        back
        className="govuk-!-margin-bottom-6"
        to={generatePath(releaseApiDataSetsRoute.fullPath, {
          releaseVersionId: releaseVersion.id,
          publicationId: releaseVersion.publicationId,
        })}
      >
        Back to API data sets
      </Link>

      <LoadingSpinner loading={isLoading}>
        {dataSet && (
          <>
            <span className="govuk-caption-l">API data set details</span>
            <h2>{dataSet.title}</h2>

            {finaliseSection}

            {dataSet.draftVersion?.publicApiCompatible === false && (
              <WarningMessage testId="api-incompatible-warning">
                The data file for the draft version failed the API compatibility
                checks during screening. It has been added to the API by a Super
                user.
              </WarningMessage>
            )}

            <SummaryList
              className="govuk-!-margin-bottom-8"
              testId="data-set-summary"
            >
              <SummaryListItem term="Status">
                <Tag colour={getDataSetStatusColour(dataSet.status)}>
                  {dataSet.status}
                </Tag>
              </SummaryListItem>
              <SummaryListItem term="Summary">
                <PlainTextContent text={dataSet.summary} />
              </SummaryListItem>
            </SummaryList>

            {showDraftVersionTasks && dataSet.draftVersion && (
              <div className="govuk-grid-row" data-testid="draft-version-tasks">
                <div className={columnSizeClassName}>
                  <h3>Draft version tasks</h3>

                  {showComparison ? (
                    <p data-testid="draft-version-tasks-intro">
                      {getDraftVersionTasksIntro(sectionsRequiringAction)}
                    </p>
                  ) : (
                    <>
                      <p>
                        To publish the draft version of the API data set, the
                        following tasks need to be completed:
                      </p>

                      <TaskList className="govuk-!-margin-bottom-8">
                        <ApiDataSetMappingTaskListItem
                          id="map-locations-task"
                          isPatch={isPatch}
                          mappingCompleteForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.locationsComplete ?? false
                          }
                          majorChangesForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.locationsHaveMajorChange ?? false
                          }
                          mappingPageRoute={mappingRoutes.locations}
                          taskText="Map locations"
                          taskHintText="Define the changes to locations in this version."
                        />

                        <ApiDataSetMappingTaskListItem
                          id="map-filters-task"
                          isPatch={isPatch}
                          mappingCompleteForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.filtersComplete ?? false
                          }
                          majorChangesForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.filtersHaveMajorChange ?? false
                          }
                          mappingPageRoute={mappingRoutes.filters}
                          taskText="Map filters"
                          taskHintText="Define the changes to filters in this version."
                        />

                        <ApiDataSetMappingTaskListItem
                          id="map-indicators-task"
                          isPatch={isPatch}
                          mappingCompleteForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.indicatorsComplete ?? false
                          }
                          majorChangesForFacet={
                            dataSet.draftVersion.mappingStatus
                              ?.indicatorsHaveMajorChange ?? false
                          }
                          mappingPageRoute={mappingRoutes.indicators}
                          taskText="Map indicators"
                          taskHintText="Define the changes to indicators in this version."
                        />
                      </TaskList>
                    </>
                  )}
                </div>
              </div>
            )}

            {showComparison &&
            dataSet.latestLiveVersion &&
            dataSet.draftVersion ? (
              <LoadingSpinner loading={isLoadingMappings}>
                <ApiDataSetVersionComparison
                  changes={versionChanges}
                  draftActions={draftVersionActions}
                  draftVersion={dataSet.draftVersion}
                  isPatch={isPatch}
                  liveActions={liveVersionActions}
                  liveDataSetUrl={liveDataSetUrl}
                  liveVersion={dataSet.latestLiveVersion}
                  mappingRoutes={mappingRoutes}
                  publicationId={releaseVersion.publicationId}
                />
              </LoadingSpinner>
            ) : (
              <div className="govuk-grid-row">
                {liveVersionSummary && (
                  <div className={columnSizeClassName}>
                    {dataSet.draftVersion ? (
                      <SummaryCard
                        heading="Live version details"
                        headingTag="h3"
                      >
                        {liveVersionSummary}
                      </SummaryCard>
                    ) : (
                      <>
                        <h3>Live version details</h3>
                        {liveVersionSummary}
                      </>
                    )}
                  </div>
                )}
                {draftVersionSummary && (
                  <div className={columnSizeClassName}>
                    {dataSet.latestLiveVersion ? (
                      <SummaryCard
                        heading="Draft version details"
                        headingTag="h3"
                      >
                        {draftVersionSummary}
                      </SummaryCard>
                    ) : (
                      <>
                        <h3>Draft version details</h3>
                        {draftVersionSummary}
                      </>
                    )}
                  </div>
                )}
              </div>
            )}
            {user?.permissions.canManagePublicApiDataSets &&
              canUpdateRelease &&
              !dataSet.draftVersion &&
              !dataSet.previousReleaseIds.includes(
                releaseVersion.releaseId,
              ) && (
                <ApiDataSetCreateModal
                  buttonText="Create a new version of this data set"
                  publicationId={releaseVersion.publicationId}
                  releaseVersionId={releaseVersion.id}
                  submitText="Confirm new data set version"
                  title="Create a new API data set version"
                  onSubmit={async ({ releaseFileId }) => {
                    await apiDataSetVersionService.createVersion({
                      dataSetId: dataSet.id,
                      releaseFileId,
                    });
                    await refetch();
                  }}
                />
              )}
          </>
        )}
      </LoadingSpinner>
    </>
  );
}

function getDraftVersionTasksIntro(sectionsRequiringAction: number): string {
  if (sectionsRequiringAction === 0) {
    return 'All mappings are complete. Check the draft version details, then finalise this data set version.';
  }

  return `To publish the draft version of the API data set, follow the action required under the draft version details (${sectionsRequiringAction} ${
    sectionsRequiringAction === 1 ? 'section needs' : 'sections need'
  } action).`;
}

function getVersionChanges({
  dataSet,
  filtersMapping,
  indicatorsMapping,
  locationsMapping,
}: {
  dataSet?: ApiDataSet;
  filtersMapping?: FiltersMapping;
  indicatorsMapping?: IndicatorsMapping;
  locationsMapping?: LocationsMapping;
}): ApiDataSetVersionChanges | undefined {
  const mappingStatus = dataSet?.draftVersion?.mappingStatus;

  if (
    !dataSet?.latestLiveVersion ||
    !mappingStatus ||
    !filtersMapping ||
    !indicatorsMapping ||
    !locationsMapping
  ) {
    return undefined;
  }

  const hasRemovedGeographicLevels =
    getRemovedGeographicLevels(
      dataSet.latestLiveVersion.geographicLevels,
      dataSet.draftVersion?.geographicLevels,
    ).length > 0;

  try {
    return {
      locations: getLocationChanges(locationsMapping, {
        hasMajorChange:
          mappingStatus.locationsHaveMajorChange || hasRemovedGeographicLevels,
      }),
      filters: getFilterChanges(filtersMapping, {
        hasMajorChange: mappingStatus.filtersHaveMajorChange,
      }),
      indicators: getIndicatorChanges(indicatorsMapping, {
        hasMajorChange: mappingStatus.indicatorsHaveMajorChange,
      }),
    };
  } catch (error) {
    // The mappings are inconsistent, so fall back
    // to showing the contents without changes.
    logger.error(error);
    return undefined;
  }
}

function getDataSetStatusColour(status: DataSetStatus): TagProps['colour'] {
  switch (status) {
    case 'Deprecated':
      return 'purple';
    case 'Withdrawn':
      return 'red';
    default:
      return 'blue';
  }
}
