import { PublicationListSummary } from '@common/services/publicationService';
import { PaginatedList } from '@common/services/types/pagination';
import createStatisticalReleasesListRequest from '@frontend/modules/search-data/utils/createStatisticalReleasesListRequest';
import azurePublicationService from '@frontend/services/azurePublicationService';
import { UseQueryOptions } from '@tanstack/react-query';
import { ParsedUrlQuery } from 'querystring';

const azurePublicationQueries = {
  listStatisticalReleases(
    query: ParsedUrlQuery,
  ): UseQueryOptions<PaginatedList<PublicationListSummary>> {
    return {
      queryKey: ['listPublications', query],
      queryFn: async () =>
        azurePublicationService.listStatisticalReleases(
          createStatisticalReleasesListRequest(query),
        ),
    };
  },
} as const;

export default azurePublicationQueries;
