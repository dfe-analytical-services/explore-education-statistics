import { useTenant } from '@common/contexts/TenantContext';
import React from 'react';
import { Head } from '@unhead/react';

export default function PageMetaTitle({ title }: { title: string }) {
  const { service } = useTenant();

  return (
    <Head>
      <title>{`${title} - ${service.nameStartSentence} - GOV.UK`}</title>
    </Head>
  );
}
