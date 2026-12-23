import ApiDataSetChangeGroups, {
  ApiDataSetChangeGroup,
} from '@admin/pages/release/data/components/ApiDataSetChangeGroups';
import ApiDataSetChangeItemContent from '@admin/pages/release/data/components/ApiDataSetChangeItemContent';
import ApiDataSetChangeList, {
  ApiDataSetChangeListViewAll,
} from '@admin/pages/release/data/components/ApiDataSetChangeList';
import { ApiDataSetChangeItem } from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import React from 'react';

interface Props {
  grouped?: boolean;
  id: string;
  itemNamePlural: string;
  items: ApiDataSetChangeItem[];
  version: 'live' | 'draft';
  viewAll?: ApiDataSetChangeListViewAll;
}

/**
 * Renders change items as a flat list, or grouped by
 * their group (e.g. geographic level or filter).
 */
export default function ApiDataSetChangeItems({
  grouped = false,
  id,
  itemNamePlural,
  items,
  version,
  viewAll,
}: Props) {
  if (grouped) {
    return (
      <ApiDataSetChangeGroups
        groups={groupItems(items, version)}
        id={id}
        viewAll={viewAll}
      />
    );
  }

  return (
    <ApiDataSetChangeList
      id={id}
      itemNamePlural={itemNamePlural}
      items={items.map(item => ({
        key: item.key,
        content: <ApiDataSetChangeItemContent item={item} version={version} />,
      }))}
      viewAll={viewAll}
    />
  );
}

function groupItems(
  items: ApiDataSetChangeItem[],
  version: 'live' | 'draft',
): ApiDataSetChangeGroup[] {
  const groups = new Map<string, ApiDataSetChangeGroup>();

  items.forEach(item => {
    const groupKey = item.groupKey ?? '';

    if (!groups.has(groupKey)) {
      groups.set(groupKey, {
        key: groupKey,
        label: item.groupLabel ?? groupKey,
        items: [],
      });
    }

    groups.get(groupKey)?.items.push({
      key: item.key,
      content: <ApiDataSetChangeItemContent item={item} version={version} />,
    });
  });

  return [...groups.values()];
}
