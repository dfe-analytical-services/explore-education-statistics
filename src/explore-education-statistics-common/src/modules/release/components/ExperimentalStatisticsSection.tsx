import { useTenant } from '@common/contexts/TenantContext';
import { ReleaseTypeSectionProps } from '@common/modules/release/components/ReleaseTypeSection';
import React from 'react';

export default function ExperimentalStatisticsSection({
  showHeading = true,
}: ReleaseTypeSectionProps) {
  const { organisation, officialStatisticsStandardsUrl } = useTenant();

  return (
    <>
      {showHeading && <h3>Experimental statistics</h3>}
      <p>
        These statistics are experimental statistics undergoing evaluation. They
        have been developed under the guidance of the Head of Profession for
        Statistics and published to involve users and stakeholders at an early
        stage in assessing their suitability and quality.
      </p>
      <p>
        Experimental official statistics have been produced as far as possible
        in line with the Code of Practice for Statistics.
      </p>
      <p>This can be broadly interpreted to mean that these statistics are:</p>
      <ul>
        <li>managed impartially and objectively in the public interest</li>

        <li>meet identified user needs</li>

        <li>produced according to sound methods</li>

        <li>well explained and readily accessible</li>
      </ul>
      {officialStatisticsStandardsUrl && (
        <p>
          Find out more about the standards we follow to produce these
          statistics through our{' '}
          <a
            href={officialStatisticsStandardsUrl}
            rel="noopener noreferrer nofollow"
            target="_blank"
          >
            Standards for official statistics published by{' '}
            {organisation.acronym || organisation.nameWithArticleMidSentence}{' '}
            guidance (opens in new tab)
          </a>
          .
        </p>
      )}
    </>
  );
}
