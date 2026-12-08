import ButtonLink from '@admin/components/ButtonLink';
import RolloverStatusTag, {
  getRolloverRowClassName,
} from '@admin/components/RolloverStatusTag';
import RolloverReviewBanner from '@admin/pages/release/components/RolloverReviewBanner';
import DataBlockActions from '@admin/pages/release/datablocks/components/DataBlockActions';
import FeaturedTablesTable from '@admin/pages/release/datablocks/components/FeaturedTablesTable';
import dataBlockQueries from '@admin/queries/dataBlockQueries';
import featuredTableQueries from '@admin/queries/featuredTableQueries';
import permissionQueries from '@admin/queries/permissionQueries';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import {
  releaseDataBlockCreateRoute,
  releaseDataBlockEditRoute,
  ReleaseRouteParams,
  releaseTableToolRoute,
} from '@admin/routes/releaseRoutes';
import { ReleaseDataBlockSummary } from '@admin/services/dataBlockService';
import featuredTableService, {
  FeaturedTable,
} from '@admin/services/featuredTableService';
import FormattedDate from '@common/components/FormattedDate';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import SortedTableHeader, {
  TableSort,
} from '@common/components/SortedTableHeader';
import VisuallyHidden from '@common/components/VisuallyHidden';
import WarningMessage from '@common/components/WarningMessage';
import React, { useCallback, useMemo, useState } from 'react';
import { generatePath, useParams } from 'react-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import orderBy from 'lodash/orderBy';

type DataBlockSortColumn =
  'name' | 'dataSetTitle' | 'hasChart' | 'inContent' | 'created';

const dataBlockSortValues: Record<
  DataBlockSortColumn,
  (dataBlock: ReleaseDataBlockSummary) => string | boolean
> = {
  name: dataBlock => dataBlock.name.toLowerCase(),
  dataSetTitle: dataBlock => dataBlock.dataSetTitle.toLowerCase(),
  hasChart: dataBlock => dataBlock.chartsCount > 0,
  inContent: dataBlock => dataBlock.inContent,
  created: dataBlock => dataBlock.created ?? '',
};

const ReleaseDataBlocksPage = () => {
  const { publicationId, releaseVersionId } =
    useParams<ReleaseRouteParams>() as ReleaseRouteParams;

  const queryClient = useQueryClient();

  const [sort, setSort] = useState<TableSort<DataBlockSortColumn>>({
    column: 'name',
    direction: 'ascending',
  });

  const listFeaturedTablesQuery = useMemo(
    () => featuredTableQueries.list(releaseVersionId),
    [releaseVersionId],
  );
  const listDataBlocksQuery = useMemo(
    () => dataBlockQueries.list(releaseVersionId),
    [releaseVersionId],
  );

  const { data: dataBlocks = [], isLoading: isLoadingDataBlocks } =
    useQuery(listDataBlocksQuery);
  const { data: featuredTables = [], isLoading: isLoadingFeaturedTables } =
    useQuery(listFeaturedTablesQuery);
  const { data: canUpdateRelease = true, isLoading: isLoadingPermissions } =
    useQuery(permissionQueries.canUpdateRelease(releaseVersionId));

  const handleDeleteConfirm = useCallback(
    async (deletedDataBlockVersionId?: string) => {
      if (!deletedDataBlockVersionId) {
        return;
      }

      queryClient.setQueryData(
        listDataBlocksQuery.queryKey,
        dataBlocks.filter(
          dataBlock => dataBlock.id !== deletedDataBlockVersionId,
        ),
      );

      queryClient.setQueryData(
        listFeaturedTablesQuery.queryKey,
        featuredTables.filter(
          table => table.dataBlockVersionId !== deletedDataBlockVersionId,
        ),
      );
      await Promise.all([
        queryClient.invalidateQueries({
          queryKey: listDataBlocksQuery.queryKey,
        }),
        queryClient.invalidateQueries({
          queryKey: listFeaturedTablesQuery.queryKey,
        }),
        queryClient.invalidateQueries({
          queryKey:
            releaseVersionQueries.getRolloverReviewSummary(releaseVersionId)
              .queryKey,
        }),
      ]);
    },
    [
      dataBlocks,
      featuredTables,
      listDataBlocksQuery.queryKey,
      listFeaturedTablesQuery.queryKey,
      queryClient,
      releaseVersionId,
    ],
  );

  const handleSaveOrder = useCallback(
    async (reorderedTables: FeaturedTable[]) => {
      await featuredTableService.reorderFeaturedTables(
        releaseVersionId,
        reorderedTables?.map(table => table.id) ?? [],
      );
      await queryClient.invalidateQueries({
        queryKey: listFeaturedTablesQuery.queryKey,
      });
    },
    [listFeaturedTablesQuery, queryClient, releaseVersionId],
  );

  const createPath = generatePath(releaseDataBlockCreateRoute.fullPath, {
    publicationId,
    releaseVersionId,
  });

  const sortedDataBlocks = useMemo(() => {
    const unfeaturedDataBlocks = dataBlocks.filter(dataBlock => {
      return !featuredTables.find(
        table => table.dataBlockVersionId === dataBlock.id,
      );
    });

    return orderBy(
      unfeaturedDataBlocks,
      // Sort by name as well, so that rows with equal values keep a stable order
      [dataBlockSortValues[sort.column], dataBlockSortValues.name],
      [sort.direction === 'ascending' ? 'asc' : 'desc', 'asc'],
    );
  }, [dataBlocks, featuredTables, sort]);

  const showRolloverColumn = sortedDataBlocks.some(
    dataBlock => dataBlock.rolloverStatus,
  );

  const handleSortChange = useCallback((column: DataBlockSortColumn) => {
    setSort(currentSort =>
      currentSort.column === column
        ? {
            column,
            direction:
              currentSort.direction === 'ascending'
                ? 'descending'
                : 'ascending',
          }
        : { column, direction: 'ascending' },
    );
  }, []);

  if (isLoadingDataBlocks || isLoadingFeaturedTables || isLoadingPermissions) {
    return <LoadingSpinner />;
  }

  return (
    <>
      <h2>Data blocks</h2>

      <InsetText>
        <h3>Before you start</h3>
        <p>
          A data block is a smaller cut of data from your original file that you
          can embed into your publication as a presentation table, build charts
          from, or link users directly to.
        </p>
        <p>
          Featured tables are data blocks that are also available when the
          publication is selected via the table builder.
        </p>
      </InsetText>

      <RolloverReviewBanner tab="dataBlocks" />

      {canUpdateRelease && dataBlocks.length > 5 && (
        <ButtonLink to={createPath}>Create data block</ButtonLink>
      )}

      {!canUpdateRelease && (
        <>
          <WarningMessage>
            This release has been approved, and can no longer be updated.
          </WarningMessage>

          <ButtonLink
            to={generatePath(releaseTableToolRoute.fullPath, {
              publicationId,
              releaseVersionId,
            })}
          >
            Go to table tool
          </ButtonLink>
        </>
      )}

      {!dataBlocks.length && (
        <InsetText>No data blocks have been created.</InsetText>
      )}

      {featuredTables.length > 0 && (
        <FeaturedTablesTable
          canUpdateRelease={canUpdateRelease}
          dataBlocks={dataBlocks}
          featuredTables={featuredTables}
          publicationId={publicationId}
          releaseVersionId={releaseVersionId}
          handleDeleteConfirm={handleDeleteConfirm}
          onSaveOrder={handleSaveOrder}
        />
      )}

      {sortedDataBlocks.length > 0 && (
        <div className="table-container">
          <table data-testid="dataBlocks">
            <caption className="govuk-table__caption--m">
              Data blocks
              <VisuallyHidden> (column headers are sortable)</VisuallyHidden>
            </caption>
            <thead>
              <tr>
                <SortedTableHeader
                  className="govuk-!-width-one-quarter"
                  column="name"
                  label="Data block"
                  sort={sort}
                  onClick={handleSortChange}
                />
                <SortedTableHeader
                  className="govuk-!-width-one-quarter"
                  column="dataSetTitle"
                  label="Data file"
                  sort={sort}
                  onClick={handleSortChange}
                />
                <SortedTableHeader
                  column="hasChart"
                  label="Has chart"
                  sort={sort}
                  onClick={handleSortChange}
                />
                <SortedTableHeader
                  column="inContent"
                  label="In content"
                  sort={sort}
                  onClick={handleSortChange}
                />
                <SortedTableHeader
                  column="created"
                  label="Created date"
                  sort={sort}
                  onClick={handleSortChange}
                />
                {showRolloverColumn && <th scope="col">Rollover status</th>}
                <th scope="col" className="govuk-table__header--actions">
                  Actions
                </th>
              </tr>
            </thead>
            <tbody>
              {sortedDataBlocks.map(dataBlock => (
                <tr
                  className={
                    showRolloverColumn
                      ? getRolloverRowClassName(dataBlock.rolloverStatus)
                      : undefined
                  }
                  key={dataBlock.id}
                >
                  <td>{dataBlock.name}</td>
                  <td>{dataBlock.dataSetTitle}</td>
                  <td>{dataBlock.chartsCount > 0 ? 'Yes' : 'No'}</td>
                  <td>{dataBlock.inContent ? 'Yes' : 'No'}</td>
                  <td>
                    {dataBlock.created ? (
                      <FormattedDate format="d MMMM yyyy HH:mm">
                        {dataBlock.created}
                      </FormattedDate>
                    ) : (
                      'Not available'
                    )}
                  </td>
                  {showRolloverColumn && (
                    <td>
                      <RolloverStatusTag
                        rolloverStatus={dataBlock.rolloverStatus}
                      />
                    </td>
                  )}
                  <td className="govuk-table__cell--actions govuk-!-width-one-quarter">
                    <DataBlockActions
                      canUpdateRelease={canUpdateRelease}
                      dataBlock={dataBlock}
                      editLink={generatePath(
                        releaseDataBlockEditRoute.fullPath,
                        {
                          publicationId,
                          releaseVersionId,
                          dataBlockVersionId: dataBlock.id,
                        },
                      )}
                      publicationId={publicationId}
                      releaseVersionId={releaseVersionId}
                      onDeleteConfirm={() => handleDeleteConfirm(dataBlock.id)}
                    />
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {canUpdateRelease && (
        <ButtonLink to={createPath}>Create data block</ButtonLink>
      )}
    </>
  );
};

export default ReleaseDataBlocksPage;
