import { BaseErrorSummary } from '@common/components/ErrorSummary';
import React, { ReactNode } from 'react';

interface Props {
  children: ReactNode;
  title?: string;
}

/**
 * The "Action required" box for a rollover release, reusing the error summary
 * box's styling. Each child should be an `li`.
 */
export default function RolloverActionBanner({
  children,
  title = 'Action required',
}: Props) {
  return (
    <BaseErrorSummary
      title={title}
      testId="rollover-action-banner"
      updateDocumentTitle={false}
    >
      <ul className="govuk-list govuk-error-summary__list">{children}</ul>
    </BaseErrorSummary>
  );
}
