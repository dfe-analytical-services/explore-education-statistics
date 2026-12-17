import { useTenant } from '@common/contexts/TenantContext';
import Page from '@admin/components/Page';
import SignInButton from '@admin/components/SignInButton';
import React from 'react';

export default function SignInPage() {
  const { service, organisation } = useTenant();

  return (
    <Page title="Sign in" caption={service.nameStartSentence}>
      <p>
        Use this service to create and publish {organisation.name}
        {organisation.acronym && ` (${organisation.acronym})`} official and
        accredited official statistics.
      </p>
      <SignInButton />
    </Page>
  );
}
