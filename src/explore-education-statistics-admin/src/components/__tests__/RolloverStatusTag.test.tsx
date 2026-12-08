import RolloverStatusTag, {
  getRolloverRowClassName,
} from '@admin/components/RolloverStatusTag';
import {
  RolloverDependentStatus,
  RolloverItemStatus,
} from '@admin/services/types/rolloverItemStatus';
import { render, screen } from '@testing-library/react';
import React from 'react';

describe('RolloverStatusTag', () => {
  function rolloverStatus(status: RolloverDependentStatus): RolloverItemStatus {
    return { status, pendingDataFileIds: [] };
  }

  test.each<[RolloverDependentStatus, string, string]>([
    ['DataFilePending', 'Data file pending', 'govuk-tag--pink'],
    ['ValidationRequired', 'Validation required', 'govuk-tag--pink'],
    ['ValidatedUnchanged', 'Validated: unchanged', 'govuk-tag--green'],
    ['ValidatedWithChanges', 'Validated: with changes', 'govuk-tag--green'],
  ])('renders %s as a tag', (status, label, colourClass) => {
    render(<RolloverStatusTag rolloverStatus={rolloverStatus(status)} />);

    expect(screen.getByText(label)).toHaveClass(colourClass);
  });

  test('renders N/A as plain text when there is no status', () => {
    const { container } = render(<RolloverStatusTag />);

    expect(container).toHaveTextContent('N/A');
    expect(container.querySelector('.govuk-tag')).not.toBeInTheDocument();
  });

  describe('getRolloverRowClassName', () => {
    test('only validation required rows get the coloured border', () => {
      expect(
        getRolloverRowClassName(rolloverStatus('ValidationRequired')),
      ).toBe('row validationRequired');
      expect(getRolloverRowClassName(rolloverStatus('DataFilePending'))).toBe(
        'row',
      );
      expect(
        getRolloverRowClassName(rolloverStatus('ValidatedWithChanges')),
      ).toBe('row');
      expect(getRolloverRowClassName(undefined)).toBe('row');
    });
  });
});
