import { ExpandedDataSet } from '@common/modules/charts/types/dataSet';
import getLocationLabel from '@admin/pages/release/datablocks/components/chart/utils/getLocationLabel';
import compact from 'lodash/compact';

/**
 * Create a human readable label for a {@param dataSet}.
 */
export default function generateDataSetLabel(dataSet: ExpandedDataSet): string {
  const labels = compact([
    ...dataSet.filters
      .filter(filter => !filter.isAutoSelect)
      .map(filter => filter.label),
    dataSet.location ? getLocationLabel(dataSet.location) : 'All locations',
    dataSet.timePeriod?.label ?? 'All time periods',
  ]);

  return `${dataSet.indicator.label}${
    labels.length ? ` (${labels.join(', ')})` : ''
  }`;
}
