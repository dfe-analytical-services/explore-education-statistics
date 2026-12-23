import { useTenant } from '@common/contexts/TenantContext';
import React from 'react';

/**
 * A mailto link to the brand's contact email, with the address as its text.
 */
export default function ContactEmailLink() {
  const { contactEmail } = useTenant();

  return <a href={`mailto:${contactEmail}`}>{contactEmail}</a>;
}
