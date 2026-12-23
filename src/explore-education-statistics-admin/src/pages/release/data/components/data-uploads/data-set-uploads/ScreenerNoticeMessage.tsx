import ContactEmailLink from '@admin/components/ContactEmailLink';
import WarningMessage from '@common/components/WarningMessage';
import { useTenant } from '@common/contexts/TenantContext';
import React from 'react';

interface Props {
  hasFailures: boolean;
  hasWarnings: boolean;
}

/**
 * The notice shown above every tab of the data set upload details modal.
 * Failures take precedence over warnings.
 */
export default function ScreenerNoticeMessage({
  hasFailures,
  hasWarnings,
}: Props) {
  const { service } = useTenant();

  if (hasFailures) {
    return (
      <WarningMessage>
        You will need to delete this file (close this window, and select "Delete
        files"), fix the failed tests and upload again. If you have any
        questions, please get in touch with the {service.nameMidSentence} team
        at <ContactEmailLink />.
      </WarningMessage>
    );
  }

  if (hasWarnings) {
    return (
      <WarningMessage>
        You will need to review each warning before continuing the file upload
      </WarningMessage>
    );
  }

  return null;
}
