import ApiDataSetLocationCode from '@admin/pages/release/data/components/ApiDataSetLocationCode';
import {
  ApiDataSetChangeItem,
  removedChangeTypes,
} from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import { LocationOptionSource } from '@admin/services/apiDataSetVersionService';
import Tag from '@common/components/Tag';
import VisuallyHidden from '@common/components/VisuallyHidden';
import React from 'react';

interface Props {
  item: ApiDataSetChangeItem;
  /**
   * Which version the item is being shown for. Live items show the live
   * label with a `Removed` or `Mapped` tag. Draft items show the draft label,
   * or `old → new` for mapped items.
   */
  version: 'live' | 'draft';
}

export default function ApiDataSetChangeItemContent({ item, version }: Props) {
  const { source, candidate, type } = item;

  if (version === 'live') {
    if (!source) {
      return null;
    }

    return (
      <>
        {source.label}
        {removedChangeTypes.includes(type) && (
          <Tag className="govuk-!-margin-left-2" colour="red">
            Removed
          </Tag>
        )}
        {type === 'Mapped' && (
          <Tag className="govuk-!-margin-left-2" colour="blue">
            Mapped
          </Tag>
        )}
        <ApiDataSetLocationCode location={source} />
      </>
    );
  }

  if (type === 'Mapped' && source && candidate) {
    return (
      <>
        {source.label}
        <span aria-hidden> → </span>
        <VisuallyHidden> mapped to </VisuallyHidden>
        {candidate.label}
        <ApiDataSetLocationCode location={candidate} />
      </>
    );
  }

  const label = candidate ?? source;

  return label ? <ItemLabel item={label} /> : null;
}

function ItemLabel({ item }: { item: LocationOptionSource }) {
  return (
    <>
      {item.label}
      <ApiDataSetLocationCode location={item} />
    </>
  );
}
