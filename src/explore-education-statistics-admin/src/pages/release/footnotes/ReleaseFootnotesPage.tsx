import Button from '@common/components/Button';
import ButtonLink from '@admin/components/ButtonLink';
import Link from '@admin/components/Link';
import RolloverReviewBanner from '@admin/pages/release/components/RolloverReviewBanner';
import FootnotesList from '@admin/pages/release/footnotes/components/FootnotesList';
import releaseVersionQueries from '@admin/queries/releaseVersionQueries';
import {
  releaseDataRoute,
  releaseFootnotesCreateRoute,
  ReleaseRouteParams,
} from '@admin/routes/releaseRoutes';
import footnoteService, { Footnote } from '@admin/services/footnoteService';
import permissionService from '@admin/services/permissionService';
import InsetText from '@common/components/InsetText';
import LoadingSpinner from '@common/components/LoadingSpinner';
import WarningMessage from '@common/components/WarningMessage';
import useAsyncHandledRetry from '@common/hooks/useAsyncHandledRetry';
import useToggle from '@common/hooks/useToggle';
import { useQueryClient } from '@tanstack/react-query';
import classNames from 'classnames';
import React from 'react';
import { generatePath, useParams } from 'react-router';

const ReleaseFootnotesPage = () => {
  const { publicationId, releaseVersionId } =
    useParams<ReleaseRouteParams>() as ReleaseRouteParams;
  const [isReordering, toggleIsReordering] = useToggle(false);
  const queryClient = useQueryClient();

  const { value: canUpdateRelease = false, isLoading: isPermissionLoading } =
    useAsyncHandledRetry(
      () => permissionService.canUpdateRelease(releaseVersionId),
      [releaseVersionId],
    );

  const { value: footnoteMeta, isLoading: isFootnoteMetaLoading } =
    useAsyncHandledRetry(
      () => footnoteService.getFootnoteMeta(releaseVersionId),
      [releaseVersionId],
    );

  const {
    value: footnotes,
    setState: setFootnotes,
    isLoading: isFootnotesLoading,
  } = useAsyncHandledRetry(
    () => footnoteService.getFootnotes(releaseVersionId),
    [releaseVersionId],
  );

  const handleReorder = (reorderedFootnotes: Footnote[]) => {
    setFootnotes({
      value: reorderedFootnotes,
    });
  };

  const handleSaveOrder = async () => {
    await footnoteService.updateFootnotesOrder(
      releaseVersionId,
      footnotes?.map(footnote => footnote.id) ?? [],
    );
  };

  const renderInner = () => {
    if (!footnotes || !footnoteMeta) {
      return null;
    }

    if (Object.keys(footnoteMeta.subjects).length === 0 && canUpdateRelease) {
      return (
        <WarningMessage>
          Before footnotes can be created, relevant data files need to be
          uploaded. That can be done in the{' '}
          <Link
            to={generatePath(releaseDataRoute.fullPath, {
              publicationId,
              releaseVersionId,
            })}
          >
            Data and files
          </Link>{' '}
          section.
        </WarningMessage>
      );
    }

    return (
      <>
        {canUpdateRelease && (
          <div
            className={classNames('dfe-flex', {
              'dfe-justify-content--space-between': !isReordering,
              'dfe-justify-content--flex-end': isReordering,
            })}
          >
            {!isReordering && (
              <ButtonLink
                to={generatePath(releaseFootnotesCreateRoute.fullPath, {
                  publicationId,
                  releaseVersionId,
                })}
              >
                Create footnote
              </ButtonLink>
            )}

            {footnotes.length > 1 && !isReordering && (
              <Button
                className="govuk-!-margin-left-auto"
                variant="secondary"
                onClick={toggleIsReordering.on}
              >
                Reorder footnotes
              </Button>
            )}
          </div>
        )}

        <FootnotesList
          publicationId={publicationId}
          releaseVersionId={releaseVersionId}
          footnotes={footnotes}
          footnoteMeta={footnoteMeta}
          canUpdateRelease={canUpdateRelease}
          isReordering={isReordering}
          onConfirmReordering={async () => {
            await handleSaveOrder();
            toggleIsReordering();
          }}
          onDelete={async footnote => {
            await footnoteService.deleteFootnote(releaseVersionId, footnote.id);
            setFootnotes({
              value: footnotes?.filter(f => f.id !== footnote.id),
            });
            await queryClient.invalidateQueries({
              queryKey:
                releaseVersionQueries.getRolloverReviewSummary(releaseVersionId)
                  .queryKey,
            });
          }}
          onReorder={handleReorder}
        />
      </>
    );
  };

  return (
    <LoadingSpinner loading={isPermissionLoading}>
      <h2>Footnotes</h2>
      <InsetText>
        <h3>Before you start</h3>
        <p>
          A footnote should outline any necessary caveats within your data.
          These should be used sparingly, and only for information that is
          critical to understanding the data in the table or chart it refers to.
        </p>
      </InsetText>
      <RolloverReviewBanner tab="footnotes" />
      {!canUpdateRelease && (
        <WarningMessage>
          This release has been approved, and can no longer be updated.
        </WarningMessage>
      )}

      <LoadingSpinner loading={isFootnotesLoading || isFootnoteMetaLoading}>
        {renderInner()}
      </LoadingSpinner>
    </LoadingSpinner>
  );
};

export default ReleaseFootnotesPage;
