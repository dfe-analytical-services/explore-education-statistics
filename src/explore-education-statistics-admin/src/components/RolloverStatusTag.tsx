import styles from '@admin/components/RolloverStatusTag.module.scss';
import { RolloverItemStatus } from '@admin/services/types/rolloverItemStatus';
import Tag from '@common/components/Tag';
import classNames from 'classnames';
import React from 'react';

export function getRolloverRowClassName(
  rolloverStatus?: RolloverItemStatus,
): string {
  return classNames(styles.row, {
    [styles.validationRequired]:
      rolloverStatus?.status === 'ValidationRequired',
  });
}

interface Props {
  rolloverStatus?: RolloverItemStatus;
}

export default function RolloverStatusTag({ rolloverStatus }: Props) {
  switch (rolloverStatus?.status) {
    case 'DataFilePending':
      return <Tag colour="pink">Data file pending</Tag>;
    case 'ValidationRequired':
      return <Tag colour="pink">Validation required</Tag>;
    case 'ValidatedUnchanged':
      return <Tag colour="green">Validated: unchanged</Tag>;
    case 'ValidatedWithChanges':
      return <Tag colour="green">Validated: with changes</Tag>;
    default:
      // Graduated, or never rolled over.
      return <>N/A</>;
  }
}
