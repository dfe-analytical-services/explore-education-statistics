import { useTenant } from '@common/contexts/TenantContext';
import ContactEmailLink from '@admin/components/ContactEmailLink';
import Page from '@admin/components/Page';
import React from 'react';

export default function NoInvitationPage() {
  const { service } = useTenant();

  return (
    <Page title="No invitation" caption={service.nameStartSentence}>
      <p>You do not have an invitation to the service.</p>
      <p>
        You can request access to the {service.nameMidSentence} service by
        contacting <ContactEmailLink />.
      </p>
    </Page>
  );
}
