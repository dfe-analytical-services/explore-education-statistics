import { useTenant } from '@common/contexts/TenantContext';
import Page from '@admin/components/Page';
import React from 'react';
import SignInButton from '@admin/components/SignInButton';

export default function SignedOutPage() {
  const { service } = useTenant();

  return (
    <Page title="Signed out" caption={service.nameStartSentence}>
      <p>You have successfully signed out.</p>
      <SignInButton />
    </Page>
  );
}
