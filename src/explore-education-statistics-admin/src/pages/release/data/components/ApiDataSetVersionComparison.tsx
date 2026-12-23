import Link from '@admin/components/Link';
import ApiDataSetChangeItems from '@admin/pages/release/data/components/ApiDataSetChangeItems';
import ApiDataSetChangeStatusTag from '@admin/pages/release/data/components/ApiDataSetChangeStatusTag';
import styles from '@admin/pages/release/data/components/ApiDataSetVersionComparison.module.scss';
import ApiDataSetDraftSectionChanges from '@admin/pages/release/data/components/ApiDataSetDraftSectionChanges';
import { getApiDataSetVersionDetailsItems } from '@admin/pages/release/data/components/ApiDataSetVersionSummaryList';
import {
  ApiDataSetSectionChanges,
  getTimePeriodChangeStatus,
  sortChangedItemsFirst,
} from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import {
  ApiDataSetDraftVersion,
  ApiDataSetLiveVersion,
  TimePeriodRange,
} from '@admin/services/apiDataSetService';
import Tag from '@common/components/Tag';
import getTimePeriodString from '@common/modules/table-tool/utils/getTimePeriodString';
import classNames from 'classnames';
import React, { CSSProperties, ReactNode } from 'react';

export type ApiDataSetComparisonSectionKey =
  'locations' | 'indicators' | 'filters';

export type ApiDataSetVersionChanges = Record<
  ApiDataSetComparisonSectionKey,
  ApiDataSetSectionChanges
>;

interface SectionConfig {
  key: ApiDataSetComparisonSectionKey;
  term: string;
  grouped: boolean;
  itemNamePlural: string;
  mapLinkText: string;
  taskId: string;
}

const sections: SectionConfig[] = [
  {
    key: 'locations',
    term: 'Geographic levels',
    grouped: true,
    itemNamePlural: 'locations',
    mapLinkText: 'Map locations',
    taskId: 'map-locations-task',
  },
  {
    key: 'indicators',
    term: 'Indicators',
    grouped: false,
    itemNamePlural: 'indicators',
    mapLinkText: 'Map indicators',
    taskId: 'map-indicators-task',
  },
  {
    key: 'filters',
    term: 'Filters',
    grouped: true,
    itemNamePlural: 'filter options',
    mapLinkText: 'Map filters',
    taskId: 'map-filters-task',
  },
];

interface Props {
  /**
   * The changes between the versions. If not
   * provided, the contents are listed without changes.
   */
  changes?: ApiDataSetVersionChanges;
  draftActions?: ReactNode;
  draftVersion: ApiDataSetDraftVersion;
  isPatch: boolean;
  liveActions?: ReactNode;
  liveDataSetUrl: string;
  liveVersion: ApiDataSetLiveVersion;
  mappingRoutes: Record<ApiDataSetComparisonSectionKey, string>;
  publicationId: string;
}

/**
 * Side by side comparison of the live version (left)
 * and the draft version (right) of an API data set.
 */
export default function ApiDataSetVersionComparison({
  changes,
  draftActions,
  draftVersion,
  isPatch,
  liveActions,
  liveDataSetUrl,
  liveVersion,
  mappingRoutes,
  publicationId,
}: Props) {
  const liveDetails = getApiDataSetVersionDetailsItems(
    liveVersion,
    publicationId,
  );
  const draftDetails = getApiDataSetVersionDetailsItems(
    draftVersion,
    publicationId,
  );

  // Heading + details rows + contents heading + time periods,
  // sections and actions rows. Both columns must have the same
  // number of rows so they line up.
  const rowCount = 1 + liveDetails.length + 1 + 1 + sections.length + 1;

  const { mappingStatus } = draftVersion;

  const liveViewAll = { text: 'live API data set', to: liveDataSetUrl };

  return (
    <div
      className={styles.comparison}
      data-testid="version-comparison"
      style={{ '--comparison-rows': rowCount } as CSSProperties}
    >
      <div
        className={styles.column}
        data-testid="live-version-summary"
        id="live-version-summary"
      >
        <h3 className={classNames(styles.heading, styles.headingLive)}>
          Live version details
        </h3>
        <dl className={styles.list}>
          {liveDetails.map(item => (
            <ComparisonRow key={item.term} term={item.term}>
              {item.content}
            </ComparisonRow>
          ))}
        </dl>

        <h4 className={styles.subheading}>Live version contents</h4>
        <dl className={styles.list}>
          <ComparisonRow term="Time periods">
            {formatTimePeriods(liveVersion.timePeriods)}
          </ComparisonRow>

          {sections.map(section => {
            const sectionChanges = changes?.[section.key];

            return (
              <ComparisonRow isSection key={section.key} term={section.term}>
                {section.key === 'locations' && (
                  <p className="govuk-!-margin-bottom-3">
                    {liveVersion.geographicLevels.join(', ')}
                  </p>
                )}
                {sectionChanges ? (
                  <ApiDataSetChangeItems
                    grouped={section.grouped}
                    id={`live-${section.key}`}
                    itemNamePlural={section.itemNamePlural}
                    items={sortChangedItemsFirst(
                      sectionChanges.items.filter(item => item.source),
                    )}
                    version="live"
                    viewAll={liveViewAll}
                  />
                ) : (
                  <PlainList
                    id={`live-${section.key}`}
                    section={section.key}
                    version={liveVersion}
                  />
                )}
              </ComparisonRow>
            );
          })}

          <ComparisonRow isLast term="Actions">
            {liveActions}
          </ComparisonRow>
        </dl>
      </div>

      <div
        className={styles.column}
        data-testid="draft-version-summary"
        id="draft-version-summary"
      >
        <h3 className={classNames(styles.heading, styles.headingDraft)}>
          Draft version details
        </h3>
        <dl className={styles.list}>
          {draftDetails.map(item => (
            <ComparisonRow key={item.term} term={item.term}>
              {item.content}
            </ComparisonRow>
          ))}
        </dl>

        <h4 className={styles.subheading}>Draft version contents</h4>
        <dl className={styles.list}>
          <ComparisonRow term="Time periods">
            {draftVersion.timePeriods && (
              <div className={styles.statusTags}>
                <ApiDataSetChangeStatusTag
                  status={getTimePeriodChangeStatus(
                    liveVersion.timePeriods,
                    draftVersion.timePeriods,
                  )}
                  testId="time-periods-change-status"
                />
              </div>
            )}
            {formatTimePeriods(draftVersion.timePeriods)}
          </ComparisonRow>

          {sections.map(section => {
            const sectionChanges = changes?.[section.key];
            const { isComplete, hasMajorChange } = getSectionMappingStatus(
              draftVersion,
              section.key,
            );
            const unmappedCount =
              sectionChanges?.items.filter(item => item.type === 'Unmapped')
                .length ?? 0;

            return (
              <ComparisonRow
                isActionRequired={!!mappingStatus && !isComplete}
                isSection
                key={section.key}
                label={
                  <>
                    {section.term}
                    {mappingStatus && (
                      <Link
                        className={styles.keyLink}
                        to={mappingRoutes[section.key]}
                      >
                        {section.mapLinkText}
                      </Link>
                    )}
                  </>
                }
                term={section.term}
                // Matches the test ID of the previous
                // task list item for each section.
                testId={section.taskId}
              >
                {mappingStatus && (
                  <div className={styles.statusTags}>
                    <MappingStatusTag
                      id={`${section.taskId}-status`}
                      isComplete={isComplete}
                      isMajorChangeInPatch={isPatch && hasMajorChange}
                      unmappedCount={unmappedCount}
                    />
                    {isComplete && sectionChanges && (
                      <ApiDataSetChangeStatusTag
                        status={sectionChanges.status}
                        testId={`${section.key}-change-status`}
                      />
                    )}
                  </div>
                )}

                {section.key === 'locations' && (
                  <p className="govuk-!-margin-bottom-4">
                    {draftVersion.geographicLevels?.join(', ')}
                  </p>
                )}

                {sectionChanges ? (
                  <ApiDataSetDraftSectionChanges
                    changes={sectionChanges}
                    grouped={section.grouped}
                    id={`draft-${section.key}`}
                    itemNamePlural={section.itemNamePlural}
                    viewAll={{
                      text: section.mapLinkText.toLowerCase(),
                      to: mappingRoutes[section.key],
                    }}
                  />
                ) : (
                  <PlainList
                    id={`draft-${section.key}`}
                    section={section.key}
                    version={draftVersion}
                  />
                )}
              </ComparisonRow>
            );
          })}

          <ComparisonRow isLast term="Actions">
            {draftActions}
          </ComparisonRow>
        </dl>
      </div>
    </div>
  );
}

function ComparisonRow({
  children,
  isActionRequired = false,
  isLast = false,
  isSection = false,
  label,
  term,
  testId = term,
}: {
  children?: ReactNode;
  isActionRequired?: boolean;
  isLast?: boolean;
  isSection?: boolean;
  label?: ReactNode;
  term: string;
  testId?: string;
}) {
  return (
    <div
      className={classNames(styles.row, {
        [styles.sectionRow]: isSection,
        [styles.actionRequired]: isActionRequired,
        [styles.lastRow]: isLast,
      })}
      data-testid={testId}
    >
      <dt className={styles.key} data-testid={`${testId}-key`}>
        {label ?? term}
      </dt>
      <dd className={styles.value} data-testid={`${testId}-value`}>
        {children}
      </dd>
    </div>
  );
}

function MappingStatusTag({
  id,
  isComplete,
  isMajorChangeInPatch,
  unmappedCount,
}: {
  id: string;
  isComplete: boolean;
  isMajorChangeInPatch: boolean;
  unmappedCount: number;
}) {
  const getTag = () => {
    if (!isComplete) {
      return (
        <Tag colour="red">
          {unmappedCount > 0
            ? `Action required: ${unmappedCount.toLocaleString('en-GB')} unmapped`
            : 'Action required'}
        </Tag>
      );
    }

    // Major changes aren't normally allowed in patch versions.
    if (isMajorChangeInPatch) {
      return <Tag colour="red">Major Change</Tag>;
    }

    return <Tag colour="green">Complete</Tag>;
  };

  // The id is on a wrapper (as it was for the previous
  // task list status) so tests can find the tag inside it.
  return (
    <span data-testid={id} id={id}>
      {getTag()}
    </span>
  );
}

function getSectionMappingStatus(
  draftVersion: ApiDataSetDraftVersion,
  section: ApiDataSetComparisonSectionKey,
): { isComplete: boolean; hasMajorChange: boolean } {
  const { mappingStatus } = draftVersion;

  if (!mappingStatus) {
    return { isComplete: false, hasMajorChange: false };
  }

  switch (section) {
    case 'locations':
      return {
        isComplete: mappingStatus.locationsComplete,
        hasMajorChange: mappingStatus.locationsHaveMajorChange,
      };
    case 'filters':
      return {
        isComplete: mappingStatus.filtersComplete,
        hasMajorChange: mappingStatus.filtersHaveMajorChange,
      };
    default:
      return {
        isComplete: mappingStatus.indicatorsComplete,
        hasMajorChange: mappingStatus.indicatorsHaveMajorChange,
      };
  }
}

/**
 * Lists the contents of the version without any changes, used
 * when the changes are unavailable. Filters are listed by their
 * column labels as filter options are unavailable.
 */
function PlainList({
  id,
  section,
  version,
}: {
  id: string;
  section: ApiDataSetComparisonSectionKey;
  version: ApiDataSetDraftVersion | ApiDataSetLiveVersion;
}) {
  const items = getPlainItems(version, section);

  if (!items.length) {
    return null;
  }

  return (
    <ApiDataSetChangeItems
      id={id}
      itemNamePlural={section}
      items={items.map((label, index) => ({
        key: `${label}-${index}`,
        type: 'Unchanged',
        candidate: { label },
      }))}
      version="draft"
    />
  );
}

function getPlainItems(
  version: ApiDataSetDraftVersion | ApiDataSetLiveVersion,
  section: ApiDataSetComparisonSectionKey,
): string[] {
  switch (section) {
    case 'indicators':
      return version.indicators ?? [];
    case 'filters':
      return version.filters ?? [];
    default:
      // Individual locations aren't available without the
      // mappings, so only the geographic levels are shown.
      return [];
  }
}

function formatTimePeriods(timePeriods?: TimePeriodRange): string {
  return timePeriods
    ? (getTimePeriodString({ from: timePeriods.start, to: timePeriods.end }) ??
        '')
    : '';
}
