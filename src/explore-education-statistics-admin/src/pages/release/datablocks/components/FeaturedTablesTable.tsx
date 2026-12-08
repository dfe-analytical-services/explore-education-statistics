import RolloverStatusTag, {
  getRolloverRowClassName,
} from '@admin/components/RolloverStatusTag';
import DataBlockActions from '@admin/pages/release/datablocks/components/DataBlockActions';
import { FeaturedTable } from '@admin/services/featuredTableService';
import { ReleaseDataBlockSummary } from '@admin/services/dataBlockService';
import { releaseDataBlockEditRoute } from '@admin/routes/releaseRoutes';
import Button from '@common/components/Button';
import FormattedDate from '@common/components/FormattedDate';
import ReorderableList from '@common/components/ReorderableList';
import { ReorderableListItem } from '@common/components/ReorderableItem';
import reorder from '@common/utils/reorder';
import useToggle from '@common/hooks/useToggle';
import React, { useEffect, useState } from 'react';
import { generatePath } from 'react-router';
import orderBy from 'lodash/orderBy';

interface Props {
  canUpdateRelease: boolean;
  dataBlocks: ReleaseDataBlockSummary[];
  featuredTables: FeaturedTable[];
  publicationId: string;
  releaseVersionId: string;
  handleDeleteConfirm: (deletedDataBlockVersionId?: string) => Promise<void>;
  onSaveOrder: (reorderedTables: FeaturedTable[]) => Promise<void>;
}

export default function FeaturedTablesTable({
  canUpdateRelease,
  dataBlocks,
  featuredTables,
  publicationId,
  releaseVersionId,
  handleDeleteConfirm,
  onSaveOrder,
}: Props) {
  const [isReordering, toggleIsReordering] = useToggle(false);
  const [currentFeaturedTables, setCurrentFeaturedTables] =
    useState(featuredTables);

  useEffect(() => {
    setCurrentFeaturedTables(orderBy(featuredTables, 'order'));
  }, [featuredTables]);

  const showRolloverColumn = currentFeaturedTables.some(
    featuredTable =>
      dataBlocks.find(block => block.id === featuredTable.dataBlockVersionId)
        ?.rolloverStatus,
  );

  if (isReordering) {
    return (
      <ReorderableList
        heading="Reorder featured tables"
        id="featured-tables"
        list={currentFeaturedTables.reduce<ReorderableListItem[]>(
          (acc, featuredTable) => {
            const dataBlock = dataBlocks.find(
              block => block.id === featuredTable.dataBlockVersionId,
            );
            if (dataBlock) {
              acc.push({
                id: featuredTable.id,
                label: `${dataBlock.name} (${featuredTable.name})`,
              });
            }
            return acc;
          },
          [],
        )}
        onConfirm={async () => {
          await onSaveOrder(currentFeaturedTables);
          toggleIsReordering.off();
        }}
        onMoveItem={({ prevIndex, nextIndex }) => {
          const reordered = reorder(
            currentFeaturedTables,
            prevIndex,
            nextIndex,
          ).map((table, index) => ({
            ...table,
            order: index,
          }));
          setCurrentFeaturedTables(reordered);
        }}
        onReverse={() => {
          setCurrentFeaturedTables(currentFeaturedTables.toReversed());
        }}
      />
    );
  }

  return (
    <>
      <div className="dfe-flex dfe-justify-content--space-between">
        <h3>Featured tables</h3>
        {canUpdateRelease && currentFeaturedTables.length > 1 && (
          <Button
            className="govuk-!-margin-bottom-4"
            variant="secondary"
            onClick={toggleIsReordering.on}
          >
            Reorder featured tables
          </Button>
        )}
      </div>

      <div className="table-container">
        <table data-testid="featuredTables">
          <thead>
            <tr>
              <th scope="col" className="govuk-!-width-one-quarter">
                Data block name
              </th>
              <th scope="col">Data file</th>
              <th scope="col">Has chart</th>
              <th scope="col">In content</th>
              <th scope="col">Featured table name</th>
              <th scope="col">Created date</th>
              {showRolloverColumn && <th scope="col">Rollover status</th>}
              <th scope="col" className="govuk-table__header--actions">
                Actions
              </th>
            </tr>
          </thead>
          <tbody>
            {currentFeaturedTables.map(featuredTable => {
              const dataBlock = dataBlocks.find(
                block => block.id === featuredTable.dataBlockVersionId,
              );
              return dataBlock ? (
                <FeaturedTablesRow
                  canUpdateRelease={canUpdateRelease}
                  dataBlock={dataBlock}
                  featuredTable={featuredTable}
                  key={featuredTable.id}
                  link={generatePath(releaseDataBlockEditRoute.fullPath, {
                    publicationId,
                    releaseVersionId,
                    dataBlockVersionId: featuredTable.dataBlockVersionId,
                  })}
                  publicationId={publicationId}
                  showRolloverColumn={showRolloverColumn}
                  releaseVersionId={releaseVersionId}
                  handleDeleteConfirm={handleDeleteConfirm}
                />
              ) : null;
            })}
          </tbody>
        </table>
      </div>
    </>
  );
}

interface FeaturedTablesRowProps {
  canUpdateRelease: boolean;
  dataBlock: ReleaseDataBlockSummary;
  featuredTable: FeaturedTable;
  link: string;
  publicationId: string;
  releaseVersionId: string;
  showRolloverColumn: boolean;
  handleDeleteConfirm: (deletedDataBlockVersionId?: string) => Promise<void>;
}

function FeaturedTablesRow({
  canUpdateRelease,
  dataBlock,
  featuredTable,
  link,
  publicationId,
  releaseVersionId,
  showRolloverColumn,
  handleDeleteConfirm,
}: FeaturedTablesRowProps) {
  return (
    <tr
      className={
        showRolloverColumn
          ? getRolloverRowClassName(dataBlock.rolloverStatus)
          : undefined
      }
    >
      <td>{dataBlock.name}</td>
      <td>{dataBlock.dataSetTitle}</td>
      <td>{dataBlock.chartsCount > 0 ? 'Yes' : 'No'}</td>
      <td>{dataBlock.inContent ? 'Yes' : 'No'}</td>
      <td>{featuredTable.name}</td>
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
          <RolloverStatusTag rolloverStatus={dataBlock.rolloverStatus} />
        </td>
      )}
      <td className="govuk-table__cell--actions govuk-!-width-one-quarter">
        <DataBlockActions
          canUpdateRelease={canUpdateRelease}
          dataBlock={dataBlock}
          editLink={link}
          publicationId={publicationId}
          releaseVersionId={releaseVersionId}
          onDeleteConfirm={() => handleDeleteConfirm(dataBlock.id)}
        />
      </td>
    </tr>
  );
}
