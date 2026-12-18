import { useTenant } from '@common/contexts/TenantContext';
import ContactEmailLink from '@admin/components/ContactEmailLink';
import Page from '@admin/components/Page';
import React from 'react';

export default function ExpiredInvitePage() {
  const { service } = useTenant();

  return (
    <Page title="Invitation expired" caption={service.nameStartSentence}>
      <p>Your invitation to the service has expired.</p>
      <p>
        You can request access to the {service.nameMidSentence} service by
        contacting <ContactEmailLink />.
      </p>
    </Page>
  );
}
