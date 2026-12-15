import { ApiDataSetChangeStatus } from '@admin/pages/release/data/utils/getApiDataSetVersionChanges';
import Tag, { TagProps } from '@common/components/Tag';
import React from 'react';

const statusText: Record<ApiDataSetChangeStatus, string> = {
  Major: 'Major update',
  Minor: 'Minor update',
  NoChange: 'No change',
};

const statusColours: Record<ApiDataSetChangeStatus, TagProps['colour']> = {
  Major: 'blue',
  Minor: 'grey',
  NoChange: 'grey',
};

interface Props {
  className?: string;
  status: ApiDataSetChangeStatus;
  testId?: string;
}

export default function ApiDataSetChangeStatusTag({
  className,
  status,
  testId,
}: Props) {
  return (
    <Tag className={className} colour={statusColours[status]} testId={testId}>
      {statusText[status]}
    </Tag>
  );
}
