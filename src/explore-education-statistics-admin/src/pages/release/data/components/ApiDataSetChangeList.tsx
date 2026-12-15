import Link from '@admin/components/Link';
import styles from '@admin/pages/release/data/components/ApiDataSetChangeList.module.scss';
import ButtonText from '@common/components/ButtonText';
import useToggle from '@common/hooks/useToggle';
import classNames from 'classnames';
import React, { ReactNode } from 'react';

export interface ApiDataSetChangeListItem {
  key: string;
  content: ReactNode;
}

export interface ApiDataSetChangeListViewAll {
  /**
   * Shown as `View all ({count}) - {text}`.
   */
  text: string;
  to: string;
}

interface Props {
  id: string;
  items: ApiDataSetChangeListItem[];
  itemNamePlural: string;
  /**
   * Number of items shown before the list is expanded.
   */
  previewCount?: number;
  /**
   * Lists up to this length are shown in full, so the toggle
   * never hides just one or two items.
   */
  collapseAfter?: number;
  /**
   * Maximum number of items shown when the list is expanded.
   * The rest are reached with the `viewAll` link.
   */
  maxCount?: number;
  testId?: string;
  viewAll?: ApiDataSetChangeListViewAll;
}

export const defaultPreviewCount = 3;
export const defaultMaxCount = 25;
export const defaultCollapseAfter = 5;

export default function ApiDataSetChangeList({
  id,
  items,
  itemNamePlural,
  previewCount = defaultPreviewCount,
  collapseAfter = defaultCollapseAfter,
  maxCount = defaultMaxCount,
  testId = id,
  viewAll,
}: Props) {
  const [expanded, toggleExpanded] = useToggle(false);

  const isCollapsible = items.length > Math.max(collapseAfter, previewCount);
  const isCollapsed = isCollapsible && !expanded;

  // Without a `viewAll` link the full list is shown when expanded.
  // Collapsed items are rendered but hidden, so they're still
  // in the page for things like browser search.
  const renderedItems = viewAll ? items.slice(0, maxCount) : items;

  // The number of items the toggle reveals (the rest are behind `viewAll`).
  const revealCount = renderedItems.length - previewCount;

  return (
    <div data-testid={testId}>
      <ul
        className={classNames('govuk-list govuk-!-margin-bottom-1', {
          [styles.expanded]: expanded,
        })}
        id={id}
      >
        {renderedItems.map((item, index) => (
          <li hidden={isCollapsed && index >= previewCount} key={item.key}>
            {item.content}
          </li>
        ))}
      </ul>

      {viewAll && !isCollapsed && renderedItems.length < items.length && (
        <ApiDataSetChangeListViewAllLink count={items.length} {...viewAll} />
      )}

      {isCollapsible && (
        <ButtonText
          ariaControls={id}
          ariaExpanded={expanded}
          className="govuk-!-margin-bottom-1"
          onClick={toggleExpanded}
        >
          {expanded
            ? `Hide ${itemNamePlural}`
            : `Show more ${itemNamePlural} (${revealCount.toLocaleString(
                'en-GB',
              )})`}
        </ButtonText>
      )}
    </div>
  );
}

export function ApiDataSetChangeListViewAllLink({
  count,
  text,
  to,
}: ApiDataSetChangeListViewAll & { count: number }) {
  return (
    <p className="govuk-!-margin-top-2 govuk-!-margin-bottom-3">
      <Link to={to}>
        {`View all (${count.toLocaleString('en-GB')}) - ${text}`}
      </Link>
    </p>
  );
}
