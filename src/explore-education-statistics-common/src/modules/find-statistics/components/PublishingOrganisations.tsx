import OrgLogoGov from '@common/components/OrgLogoGov';
import OrgLogoNonGov from '@common/components/OrgLogoNonGov';
import { useTenant } from '@common/contexts/TenantContext';
import { Organisation } from '@common/services/types/organisation';
import styles from '@common/modules/find-statistics/components/PublishingOrganisations.module.scss';
import React from 'react';

interface Props {
  publishingOrganisations: Organisation[];
}

export default function PublishingOrganisations({
  publishingOrganisations,
}: Props) {
  const { leadPublishingOrganisationTitle } = useTenant();

  const sortedOrganisations = [...publishingOrganisations].sort((a, b) => {
    if (a.title === leadPublishingOrganisationTitle) return -1;
    if (b.title === leadPublishingOrganisationTitle) return 1;

    // Sort remaining alphabetically
    return a.title.localeCompare(b.title);
  });

  return (
    <div className={`${styles.container} govuk-!-margin-bottom-6`}>
      {sortedOrganisations.map(organisation => {
        if (organisation.useGISLogo) {
          return (
            <OrgLogoGov
              key={organisation.id}
              crestFileName={organisation.logoFileName}
              lineColourHexCode={organisation.gisLogoHexCode ?? '#003764'}
              title={organisation.title}
            />
          );
        }
        return (
          <OrgLogoNonGov
            key={organisation.id}
            title={organisation.title}
            fileName={organisation.logoFileName}
          />
        );
      })}
    </div>
  );
}
