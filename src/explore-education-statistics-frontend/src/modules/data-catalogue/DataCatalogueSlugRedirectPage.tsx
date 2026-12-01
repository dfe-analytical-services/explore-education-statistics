import getFirst from '@common/utils/getFirst';
import publicationQueries from '@frontend/queries/publicationQueries';
import { QueryClient } from '@tanstack/react-query';
import { GetServerSideProps } from 'next';
import { stringify } from 'querystring';

const DataCatalogueSlugRedirectPage = () => null;

export const getServerSideProps: GetServerSideProps = async ({ query }) => {
  const { publicationSlug, releaseSlug, ...searchQuery } = query;
  const queryClient = new QueryClient();

  const themes = await queryClient.query(
    publicationQueries.getPublicationTree({ filter: 'DataCatalogue' }),
  );
  const publication = themes
    .flatMap(theme => theme.publications)
    .find(pub => pub.slug === getFirst(publicationSlug));

  if (!publication) {
    return {
      redirect: {
        destination: '/data-catalogue',
        permanent: true,
      },
    };
  }

  const releases = releaseSlug
    ? await queryClient.query(publicationQueries.listReleases(publication.slug))
    : [];
  const release = releases.find(rel => rel.slug === getFirst(releaseSlug));

  return {
    redirect: {
      destination: `/data-catalogue?${stringify({
        ...searchQuery,
        publicationId: publication.id,
        ...(release && { releaseVersionId: release.id }),
      })}`,
      permanent: true,
    },
  };
};

export default DataCatalogueSlugRedirectPage;
