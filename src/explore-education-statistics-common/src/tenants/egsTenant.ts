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
    subjectStartSentence: 'Government',
    subjectMidSentence: 'government',
    productionUrl: 'https://explore-education-statistics.service.gov.uk',
  },
  organisation: {
    name: 'Government Statistical Service',
    nameWithArticleStartSentence: 'The Government Statistical Service',
    nameWithArticleMidSentence: 'the Government Statistical Service',
    acronym: 'GSS',
    url: 'https://analysisfunction.civilservice.gov.uk/government-statistical-service-and-statistician-group/',
    description:
      'The Government Statistical Service (GSS) is the community for all UK civil servants that collect, analyse, produce and communicate statistics.',
  },
  contactEmail: 'Explore.GOVERNMENTSTATISTICS@education.gov.uk',
  statisticsOverviewPageTitle: 'Statistics Overview',
  relatedServices: [
    {
      title: 'Research and statistics on GOV.UK',
      url: 'https://www.gov.uk/search/all?content_purpose_supergroup%5B%5D=research_and_statistics',
      description:
        'Search for research and statistics published by government departments and agencies.',
    },
    {
      title: 'StatsWales',
      url: 'https://stats.gov.wales/en-GB',
      description:
        'Find statistics and data about Wales, published by the Welsh Government.',
    },
    {
      title: 'Data about Scotland',
      url: 'https://data.gov.scot/',
      description:
        "Explore Scotland's public sector data, published by the Scottish Government.",
    },
    {
      title: 'National Data Library',
      url: 'https://www.data.gov.uk/',
      description:
        'Find UK public data to inform decisions and build services, on data.gov.uk.',
    },
    {
      title: 'Northern Ireland Statistics and Research Agency',
      url: 'https://www.nisra.gov.uk/statistics',
      description:
        'Find official statistics and research about Northern Ireland, grouped by theme.',
    },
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
