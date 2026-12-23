/* eslint-disable no-restricted-syntax */
import {
  SearchOptions,
  SearchRequestQueryTypeOptions,
} from '@azure/search-documents';
import logger from '@common/services/logger';
import { PublicationListSummary } from '@common/services/publicationService';
import { PaginatedList } from '@common/services/types/pagination';
import { ReleaseType } from '@common/services/types/releaseType';
import withMethods from '@frontend/middleware/api/withMethods';
import createStatisticalReleasesSearchOptions from '@frontend/modules/api/search/createStatisticalReleasesSearchOptions';
import { initialiseAzurePublicationsSearchClient } from '@frontend/modules/api/search/initialiseAzureSearchClient';
import withTenantFilter from '@frontend/modules/api/search/withTenantFilter';
import { ErrorBody } from '@frontend/modules/api/types/error';
import sortPublishingOrganisationTitles from '@frontend/modules/search-data/utils/sortPublishingOrganisationTitles';
import getCurrentTenant from '@frontend/utils/getCurrentTenant';
import {
  AzurePublicationListRequest,
  AzurePublicationSearchResult,
} from '@frontend/services/azurePublicationService';
import { NextApiRequest, NextApiResponse } from 'next';
import mockSearchLatestReleases from '@frontend/modules/api/search/mock-search-latest-releases';

interface Request extends NextApiRequest {
  body: {
    searchOptions: AzurePublicationListRequest & { latestReleases?: boolean };
  };
}

type SharedSearchOptionsBase = Partial<
  SearchOptions<AzurePublicationSearchResult>
> &
  SearchRequestQueryTypeOptions;

export default withMethods({
  post: async function searchStatisticalReleases(
    req: Request,
    res: NextApiResponse<PaginatedList<PublicationListSummary> | ErrorBody>,
  ) {
    const {
      body: { searchOptions },
    } = req;

    if (
      searchOptions.latestReleases === true &&
      process.env.USE_MOCK_LATEST_RELEASES === 'true'
    ) {
      return res.status(200).send(mockSearchLatestReleases());
    }

    try {
      const azureSearchClient = initialiseAzurePublicationsSearchClient();
      const { filter, orderBy, page, pageSize, search } =
        createStatisticalReleasesSearchOptions(searchOptions);

      const searchOptionsBase: SharedSearchOptionsBase = {
        includeTotalCount: true,
        orderBy: orderBy ? [orderBy] : undefined,
        queryType: !orderBy ? 'semantic' : undefined,
        searchMode: 'any',
        semanticSearchOptions: {
          configurationName: 'semantic-configuration-1',
        },
        scoringProfile: 'scoring-profile-1',
        skip: page > 1 ? (page - 1) * pageSize : 0,
        top: pageSize,
      };

      // Get all search results
      const searchResults = await azureSearchClient.search(search, {
        ...searchOptionsBase,
        highlightFields: 'title,summary,content-3',
        filter: withTenantFilter(filter),
        select: [
          'content',
          'releaseSlug',
          'releaseType',
          'releaseVersionId',
          'publicationSlug',
          'published',
          'publishingOrganisationTitles',
          'summary',
          'themeTitle',
          'title',
        ],
      });

      // Now transform response into <PaginatedList<PublicationListSummary>>
      const { count = 0, results } = searchResults;

      const publicationsResult = {
        paging: {
          totalPages: count === 0 ? 0 : Math.floor((count - 1) / pageSize) + 1,
          totalResults: count,
          page,
          pageSize,
        },
        results: [] as PublicationListSummary[],
      };

      for await (const result of results) {
        const { document } = result;
        const {
          themeTitle,
          title,
          summary,
          publicationSlug: slug,
          published,
          publishingOrganisationTitles,
          releaseVersionId: id,
          releaseSlug: latestReleaseSlug,
          releaseType: type,
        } = document;

        publicationsResult.results.push({
          theme: themeTitle,
          title,
          summary,
          highlightContent: result.highlights?.content?.join(' ... ') || null,
          highlightSummary: result.highlights?.summary?.join(' ... ') || null,
          highlightTitle: result.highlights?.title?.join(' ... ') || null,
          published: published.toString(),
          publishingOrganisationTitles: sortPublishingOrganisationTitles(
            publishingOrganisationTitles,
            getCurrentTenant().leadPublishingOrganisationTitle,
          ),
          id,
          rank: result.score,
          slug,
          latestReleaseSlug,
          type: type as ReleaseType,
        });
      }
      return res.status(200).send(publicationsResult);
    } catch (error) {
      logger.error(error);
      return res
        .status(500)
        .send({ message: 'Something went wrong', status: 500 });
    }
  },
});
