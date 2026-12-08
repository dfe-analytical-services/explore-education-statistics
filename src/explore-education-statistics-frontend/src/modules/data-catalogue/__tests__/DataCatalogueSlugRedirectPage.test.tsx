import publicationService from '@common/services/publicationService';
import { testReleases } from '@frontend/modules/data-catalogue/__data__/testReleases';
import { getServerSideProps } from '@frontend/modules/data-catalogue/DataCatalogueSlugRedirectPage';
import { testPublicationTree } from '@frontend/modules/search-data/__tests__/__data__/testPublicationTree';
import { mock } from 'jest-mock-extended';
import { GetServerSidePropsContext } from 'next';

jest.mock('@common/services/publicationService');
const mockedPublicationService = jest.mocked(publicationService);

describe('DataCatalogueSlugRedirectPage', () => {
  beforeEach(() => {
    mockedPublicationService.getPublicationTree.mockResolvedValue(
      testPublicationTree,
    );
    mockedPublicationService.listReleases.mockResolvedValue(testReleases);
  });

  afterEach(() => {
    jest.clearAllMocks();
  });

  test('redirects publication slugs to a filtered catalogue', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: { publicationSlug: 'publication-slug-1', search: 'pupils' },
    });

    expect(result).toEqual({
      redirect: {
        destination:
          '/data-catalogue?search=pupils&publicationId=publication-id-1',
        permanent: true,
      },
    });
    expect(mockedPublicationService.listReleases).not.toHaveBeenCalled();
  });

  test('preserves the release version when redirecting an older release slug', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: {
        publicationSlug: 'publication-slug-1',
        releaseSlug: 'release-slug-1',
      },
    });

    expect(result).toEqual({
      redirect: {
        destination:
          '/data-catalogue?publicationId=publication-id-1&releaseVersionId=release-1',
        permanent: true,
      },
    });
    expect(mockedPublicationService.listReleases).toHaveBeenCalledWith(
      'publication-slug-1',
    );
  });

  test('redirects unknown release slugs to the publication catalogue', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: {
        publicationSlug: 'publication-slug-1',
        releaseSlug: 'unknown',
      },
    });

    expect(result).toEqual({
      redirect: {
        destination: '/data-catalogue?publicationId=publication-id-1',
        permanent: true,
      },
    });
  });

  test('ignores a release version ID in the query when the release slug is unknown', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: {
        publicationSlug: 'publication-slug-1',
        releaseSlug: 'unknown',
        releaseVersionId: 'other-release-version-id',
      },
    });

    expect(result).toEqual({
      redirect: {
        destination: '/data-catalogue?publicationId=publication-id-1',
        permanent: true,
      },
    });
  });

  test('ignores a release version ID in the query when there is no release slug', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: {
        publicationSlug: 'publication-slug-1',
        releaseVersionId: 'other-release-version-id',
        search: 'pupils',
      },
    });

    expect(result).toEqual({
      redirect: {
        destination:
          '/data-catalogue?search=pupils&publicationId=publication-id-1',
        permanent: true,
      },
    });
  });

  test('redirects unknown publication slugs to the unfiltered catalogue', async () => {
    const result = await getServerSideProps({
      ...mock<GetServerSidePropsContext>(),
      query: { publicationSlug: 'unknown' },
    });

    expect(result).toEqual({
      redirect: { destination: '/data-catalogue', permanent: true },
    });
    expect(mockedPublicationService.listReleases).not.toHaveBeenCalled();
  });

  test('surfaces publication lookup errors', async () => {
    mockedPublicationService.getPublicationTree.mockRejectedValue(
      new Error('Lookup failed'),
    );

    await expect(
      getServerSideProps({
        ...mock<GetServerSidePropsContext>(),
        query: { publicationSlug: 'publication-slug-1' },
      }),
    ).rejects.toThrow('Lookup failed');
  });
});
