import ApiDataSetChangeItems from '@admin/pages/release/data/components/ApiDataSetChangeItems';
import { ApiDataSetChangeListViewAll } from '@admin/pages/release/data/components/ApiDataSetChangeList';
import ApiDataSetChangeStatusTag from '@admin/pages/release/data/components/ApiDataSetChangeStatusTag';
import {
  ApiDataSetChangeStatus,
  ApiDataSetItemChangeType,
  ApiDataSetSectionChanges,
} from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import upperFirst from 'lodash/upperFirst';
import React from 'react';

interface Block {
  type: ApiDataSetItemChangeType;
  title: string;
  status?: ApiDataSetChangeStatus;
  testId: string;
}

interface Props {
  changes: ApiDataSetSectionChanges;
  grouped?: boolean;
  id: string;
  itemNamePlural: string;
  viewAll?: ApiDataSetChangeListViewAll;
}

/**
 * The changes in a section of the draft version, split into blocks
 * by type of change, with changes listed before unchanged items.
 */
export default function ApiDataSetDraftSectionChanges({
  changes,
  grouped,
  id,
  itemNamePlural,
  viewAll,
}: Props) {
  const blocks: Block[] = [
    {
      type: 'Unmapped',
      title: `Unmapped ${itemNamePlural}`,
      testId: 'unmapped',
    },
    {
      type: 'NoMapping',
      title: 'No mapping available',
      status: 'Major',
      testId: 'no-mapping',
    },
    {
      type: 'Mapped',
      title: `Mapped ${itemNamePlural}`,
      status: 'Minor',
      testId: 'mapped',
    },
    {
      type: 'New',
      title: `New ${itemNamePlural}`,
      status: 'Minor',
      testId: 'new',
    },
    {
      type: 'Unchanged',
      title: `Unchanged ${itemNamePlural}`,
      testId: 'unchanged',
    },
  ];

  const blocksWithItems = blocks
    .map(block => ({
      ...block,
      items: changes.items.filter(item => item.type === block.type),
    }))
    .filter(block => block.items.length > 0);

  if (!blocksWithItems.length) {
    return <p className="govuk-!-margin-bottom-0">{`No ${itemNamePlural}`}</p>;
  }

  return (
    <>
      {blocksWithItems.map(block => (
        <div
          className="govuk-!-margin-bottom-6"
          data-testid={`${id}-${block.testId}`}
          key={block.type}
        >
          <h4 className="govuk-heading-s govuk-!-margin-bottom-2">
            {`${upperFirst(block.title)} (${block.items.length.toLocaleString(
              'en-GB',
            )})`}
          </h4>
          {block.status && (
            <ApiDataSetChangeStatusTag
              className="govuk-!-margin-bottom-3"
              status={block.status}
            />
          )}
          <ApiDataSetChangeItems
            grouped={grouped}
            id={`${id}-${block.testId}-list`}
            itemNamePlural={itemNamePlural}
            items={block.items}
            version="draft"
            viewAll={viewAll}
          />
        </div>
      ))}
    </>
  );
}
