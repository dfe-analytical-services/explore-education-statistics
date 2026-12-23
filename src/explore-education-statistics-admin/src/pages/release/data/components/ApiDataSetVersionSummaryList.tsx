import Link from '@admin/components/Link';
import ApiCompatibilityTag from '@admin/pages/release/data/components/ApiCompatibilityTag';
import getDataSetVersionStatusTagColour from '@admin/pages/release/data/components/utils/getDataSetVersionStatusColour';
import getDataSetVersionStatusText from '@admin/pages/release/data/components/utils/getDataSetVersionStatusText';
import { releaseSummaryRoute } from '@admin/routes/releaseRoutes';
import {
  ApiDataSetDraftVersion,
  ApiDataSetLiveVersion,
} from '@admin/services/apiDataSetService';
import CollapsibleList from '@common/components/CollapsibleList';
import SummaryList from '@common/components/SummaryList';
import SummaryListItem from '@common/components/SummaryListItem';
import Tag from '@common/components/Tag';
import getTimePeriodString from '@common/modules/table-tool/utils/getTimePeriodString';
import React, { ReactNode } from 'react';
import { generatePath } from 'react-router';

interface ApiDataSetVersionSummaryListProps {
  actions?: ReactNode;
  collapsibleButtonHiddenText?: string;
  dataSetVersion: ApiDataSetDraftVersion | ApiDataSetLiveVersion;
  id: string;
  publicationId: string;
  testId?: string;
}

export interface ApiDataSetVersionDetailsItem {
  term: string;
  content: ReactNode;
}

/**
 * The general details of a data set version (not its contents),
 * shared between the summary list and the version comparison.
 */
export function getApiDataSetVersionDetailsItems(
  dataSetVersion: ApiDataSetDraftVersion | ApiDataSetLiveVersion,
  publicationId: string,
): ApiDataSetVersionDetailsItem[] {
  return [
    {
      term: 'Version',
      content: (
        <Tag
          colour={getDataSetVersionStatusTagColour(dataSetVersion.status)}
        >{`v${dataSetVersion.version}`}</Tag>
      ),
    },
    {
      term: 'Status',
      content: (
        <Tag colour={getDataSetVersionStatusTagColour(dataSetVersion.status)}>
          {getDataSetVersionStatusText(dataSetVersion.status)}
        </Tag>
      ),
    },
    {
      term: 'Release',
      content: (
        <Link
          to={generatePath(releaseSummaryRoute.fullPath, {
            releaseVersionId: dataSetVersion.releaseVersion.id,
            publicationId,
          })}
        >
          {dataSetVersion.releaseVersion.title}
        </Link>
      ),
    },
    {
      term: 'Data set file',
      content: dataSetVersion.file.title,
    },
    {
      term: 'API compatible',
      content: (
        <ApiCompatibilityTag
          isCompatible={dataSetVersion.publicApiCompatible ?? undefined}
        />
      ),
    },
  ];
}

export default function ApiDataSetVersionSummaryList({
  actions,
  collapsibleButtonHiddenText,
  dataSetVersion,
  id,
  publicationId,
  testId = id,
}: ApiDataSetVersionSummaryListProps) {
  return (
    <SummaryList id={id} testId={testId}>
      {getApiDataSetVersionDetailsItems(dataSetVersion, publicationId).map(
        item => (
          <SummaryListItem key={item.term} term={item.term}>
            {item.content}
          </SummaryListItem>
        ),
      )}
      {dataSetVersion.geographicLevels && (
        <SummaryListItem term="Geographic levels">
          {dataSetVersion.geographicLevels.join(', ')}
        </SummaryListItem>
      )}
      {dataSetVersion.timePeriods && (
        <SummaryListItem term="Time periods">
          {getTimePeriodString({
            from: dataSetVersion.timePeriods.start,
            to: dataSetVersion.timePeriods.end,
          })}
        </SummaryListItem>
      )}
      {dataSetVersion.indicators && dataSetVersion.indicators.length > 0 && (
        <SummaryListItem term="Indicators">
          <CollapsibleList
            buttonClassName="govuk-!-margin-bottom-1"
            buttonHiddenText={collapsibleButtonHiddenText}
            collapseAfter={3}
            id={`${id}-indicators`}
            itemName="indicator"
            itemNamePlural="indicators"
            listClassName="govuk-!-margin-top-0 govuk-!-margin-bottom-1"
          >
            {dataSetVersion.indicators.map((indicator, index) => (
              <li key={`indicator-${index.toString()}`}>{indicator}</li>
            ))}
          </CollapsibleList>
        </SummaryListItem>
      )}
      {dataSetVersion.filters && dataSetVersion.filters.length > 0 && (
        <SummaryListItem term="Filters">
          <CollapsibleList
            buttonClassName="govuk-!-margin-bottom-1"
            buttonHiddenText={collapsibleButtonHiddenText}
            collapseAfter={3}
            id={`${id}-filters`}
            itemName="filter"
            itemNamePlural="filters"
            listClassName="govuk-!-margin-top-0 govuk-!-margin-bottom-1"
          >
            {dataSetVersion.filters.map((filter, index) => (
              <li key={`filter-${index.toString()}`}>{filter}</li>
            ))}
          </CollapsibleList>
        </SummaryListItem>
      )}
      {actions ? (
        <SummaryListItem term="Actions">{actions}</SummaryListItem>
      ) : null}
    </SummaryList>
  );
}
