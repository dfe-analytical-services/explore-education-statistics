import { Tenant } from '@common/tenants/types';

/**
 * Explore government statistics, modeled as being owned and run by
 * the Government Statistical Service (GSS) for the time-being.
 */
const egsTenant = {
  key: 'egs',
  service: {
    nameStartSentence: 'Explore government statistics',
    nameMidSentence: 'explore government statistics',
    subjectMidSentence: 'government',
    productionUrl: 'https://explore-education-statistics.service.gov.uk',
  },
  organisation: {
    name: 'Government Statistical Service',
    nameWithArticle: 'the Government Statistical Service',
    acronym: 'GSS',
    url: 'https://analysisfunction.civilservice.gov.uk/government-statistical-service-and-statistician-group/',
    description:
      'The Government Statistical Service (GSS) is the community for all UK civil servants that collect, analyse, produce and communicate statistics.',
  },
  contactEmail: 'analysis.function@ons.gov.uk',
  relatedServices: [
    {
      title: 'Office for National Statistics',
      url: 'https://www.ons.gov.uk/',
      description:
        'The Office for National Statistics (ONS) is the largest producer of official statistics in the UK.',
    },
    {
      title: 'Office for Statistics Regulation',
      url: 'https://osr.statisticsauthority.gov.uk/',
      description:
        'The Office for Statistics Regulation (OSR) is responsible for regulating official statistics.',
    },
    {
      title: 'UK Statistics Authority',
      url: 'https://uksa.statisticsauthority.gov.uk/about-the-authority/',
      description:
        "Find out about the independent statutory body that oversees the UK's official statistics.",
    },
    {
      title: 'Explore education statistics',
      url: 'https://explore-education-statistics.service.gov.uk',
      description:
        'Find, download and explore official Department for Education (DfE) statistics and data in England.',
    },
  ],
} as const satisfies Tenant;

export default egsTenant;
