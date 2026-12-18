import styles from '@admin/pages/release/data/components/ApiDataSetChangeGroups.module.scss';
import {
  ApiDataSetChangeListItem,
  ApiDataSetChangeListViewAll,
  ApiDataSetChangeListViewAllLink,
  defaultMaxCount,
} from '@admin/pages/release/data/components/ApiDataSetChangeList';
import VisuallyHidden from '@common/components/VisuallyHidden';
import useToggle from '@common/hooks/useToggle';
import classNames from 'classnames';
import React from 'react';

export interface ApiDataSetChangeGroup {
  key: string;
  label: string;
  items: ApiDataSetChangeListItem[];
}

interface Props {
  id: string;
  groups: ApiDataSetChangeGroup[];
  /**
   * Maximum number of items shown when a group is expanded.
   * The rest are reached with the `viewAll` link.
   */
  maxCount?: number;
  testId?: string;
  viewAll?: ApiDataSetChangeListViewAll;
}

/**
 * Items grouped under expandable headings
 * e.g. locations by geographic level, filter options by filter.
 */
export default function ApiDataSetChangeGroups({
  id,
  groups,
  maxCount = defaultMaxCount,
  testId = id,
  viewAll,
}: Props) {
  return (
    <div data-testid={testId}>
      {groups.map((group, index) => (
        <ApiDataSetChangeGroupSection
          key={group.key}
          group={group}
          id={`${id}-${index}`}
          maxCount={maxCount}
          viewAll={viewAll}
        />
      ))}
    </div>
  );
}

function ApiDataSetChangeGroupSection({
  group,
  id,
  maxCount,
  viewAll,
}: {
  group: ApiDataSetChangeGroup;
  id: string;
  maxCount: number;
  viewAll?: ApiDataSetChangeListViewAll;
}) {
  const [open, toggleOpen] = useToggle(false);
  const contentId = `${id}-content`;

  const visibleItems = viewAll ? group.items.slice(0, maxCount) : group.items;

  return (
    <div className={styles.group} data-testid={`${id}-group`}>
      <button
        aria-controls={contentId}
        aria-expanded={open}
        className={classNames('govuk-accordion__show-all', styles.toggle)}
        type="button"
        onClick={toggleOpen}
      >
        <span
          className={classNames('govuk-accordion-nav__chevron', {
            'govuk-accordion-nav__chevron--down': !open,
          })}
        />
        <span className="govuk-accordion__show-all-text">
          {`${group.label} (${group.items.length.toLocaleString('en-GB')})`}
          <VisuallyHidden>
            {open ? ' - hide options' : ' - show options'}
          </VisuallyHidden>
        </span>
      </button>

      <div className={styles.content} hidden={!open} id={contentId}>
        <ul className="govuk-list govuk-!-margin-bottom-0">
          {visibleItems.map(item => (
            <li key={item.key}>{item.content}</li>
          ))}
        </ul>

        {viewAll && visibleItems.length < group.items.length && (
          <ApiDataSetChangeListViewAllLink
            count={group.items.length}
            {...viewAll}
          />
        )}
      </div>
    </div>
  );
}
