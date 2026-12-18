import Page from '@admin/components/Page';
import ContactEmailLink from '@admin/components/ContactEmailLink';
import { useTenant } from '@common/contexts/TenantContext';
import Button from '@common/components/Button';
import ButtonText from '@common/components/ButtonText';
import FormProvider from '@common/components/form/FormProvider';
import Form from '@common/components/form/Form';
import {
  hasErrorMessage,
  isServerValidationError,
  mapFieldErrors,
} from '@common/validation/serverValidations';
import ModalConfirm from '@common/components/ModalConfirm';
import WarningMessage from '@common/components/WarningMessage';
import useToggle from '@common/hooks/useToggle';
import Yup from '@common/validation/yup';
import publicationQueries from '@admin/queries/publicationQueries';
import LoadingSpinner from '@common/components/LoadingSpinner';
import ButtonGroup from '@common/components/ButtonGroup';
import InviteUserPreReleaseRoleForm from '@admin/pages/users/components/InviteUserPreReleaseRoleForm';
import InviteUserPublicationRoleForm from '@admin/pages/users/components/InviteUserPublicationRoleForm';
import FormFieldTextInput from '@common/components/form/FormFieldTextInput';
import { ObjectSchema } from 'yup';
import { useQuery } from '@tanstack/react-query';
import React, { useMemo } from 'react';
import {
  PublicationRole,
  publicationRoles,
} from '@admin/services/types/PublicationRole';
import releaseQueries from '@admin/queries/releaseQueries';
import userInvitesService, {
  UserInvite,
} from '@admin/services/user-management/userInvitesService';
import FormFieldCheckbox from '@common/components/form/FormFieldCheckbox';
import { FormFieldset } from '@common/components/form';
import { useNavigate } from 'react-router';
import {
  administrationIndexRoute,
  administrationInvitedUsersRoute,
} from '@admin/routes/administrationRoutes';

export interface InviteUserPreReleaseRole {
  releaseId: string;
}

export interface InviteUserPublicationRole {
  publicationId: string;
  publicationRole: PublicationRole;
}

export interface UserInviteFormValues {
  userEmail: string;
  isSuperUser: boolean;
  userPreReleaseRoles?: InviteUserPreReleaseRole[];
  userPublicationRoles?: InviteUserPublicationRole[];
  publicationId?: string;
  publicationRole?: PublicationRole;
  releaseId?: string;
}

const errorMappings = [
  mapFieldErrors<UserInviteFormValues>({
    target: 'userEmail',
    messages: {
      UserAlreadyExists: 'User already exists',
    },
  }),
];

export default function UserInvitePage() {
  const formId = 'inviteUserForm';
  const navigate = useNavigate();
  const [showDowngradeErrorModal, toggleDowngradeErrorModal] = useToggle(false);
  const { organisation } = useTenant();

  const { data: releases, isLoading: isLoadingReleases } = useQuery(
    releaseQueries.getReleases,
  );

  const { data: publications, isLoading: isLoadingPublications } = useQuery(
    publicationQueries.getPublicationSummaries,
  );

  const isLoading = isLoadingReleases || isLoadingPublications;

  const cancelHandler = () => navigate('/administration/users/invites');

  const handleSubmit = async (values: UserInviteFormValues) => {
    const userPreReleaseRoles =
      values.userPreReleaseRoles?.map(userPreReleaseRole => {
        return {
          releaseId: userPreReleaseRole.releaseId,
        };
      }) ?? [];

    const userPublicationRoles =
      values.userPublicationRoles?.map(userPublicationRole => {
        return {
          publicationId: userPublicationRole.publicationId,
          publicationRole: userPublicationRole.publicationRole,
        };
      }) ?? [];

    const submission: UserInvite = {
      email: values.userEmail,
      isBau: values.isSuperUser,
      userPreReleaseRoles,
      userPublicationRoles,
    };

    try {
      await userInvitesService.inviteUser(submission);
    } catch (err) {
      // The user has a pending invite which already gives them the Approver
      // role on a publication that this invite would make them a Drafter on.
      // Re-inviting only ever adds roles, so they would stay an Approver.
      if (
        isServerValidationError(err) &&
        hasErrorMessage(err, ['UserAlreadyHasMorePowerfulRole'])
      ) {
        toggleDowngradeErrorModal.on();
        return;
      }

      throw err;
    }

    navigate(`/administration/users/invites`);
  };

  const validationSchema = useMemo<ObjectSchema<UserInviteFormValues>>(() => {
    return Yup.object({
      userEmail: Yup.string()
        .required('Provide the users email')
        .email('Provide a valid email address'),
      isSuperUser: Yup.boolean().required(),
      userPreReleaseRoles: Yup.array().of(
        Yup.object({
          releaseId: Yup.string().required(
            'Choose a release to give the user access to',
          ),
        }),
      ),
      userPublicationRoles: Yup.array(
        Yup.object({
          publicationId: Yup.string().required(),
          publicationRole: Yup.mixed<PublicationRole>()
            .oneOf(publicationRoles)
            .required(),
        }),
      ),
      publicationId: Yup.string(),
      publicationRole: Yup.mixed<PublicationRole>(),
      releaseId: Yup.string(),
    });
  }, []);

  return (
    <LoadingSpinner loading={isLoading}>
      <Page
        title="Invite user"
        caption="Manage access to this service"
        wide
        breadcrumbs={[
          {
            name: 'Platform administration',
            link: administrationIndexRoute.fullPath,
          },
          { name: 'Invites', link: administrationInvitedUsersRoute.fullPath },
          { name: 'Invite user' },
        ]}
      >
        <FormProvider
          errorMappings={errorMappings}
          initialValues={{
            userEmail: '',
            isSuperUser: false,
            userPublicationRoles: [],
          }}
          validationSchema={validationSchema}
        >
          <Form id={formId} onSubmit={handleSubmit}>
            <FormFieldTextInput<UserInviteFormValues>
              label="User email"
              name="userEmail"
              width={20}
              hint={
                <>
                  The invited user must be on the{' '}
                  {organisation.acronym || organisation.name} AAD. Contact{' '}
                  <ContactEmailLink /> if unsure.
                </>
              }
            />

            <FormFieldset
              id="super-user"
              legend="Access level"
              legendSize="m"
              hint="Super Users have elevated permissions."
            >
              <FormFieldCheckbox<UserInviteFormValues>
                name="isSuperUser"
                label="Super User"
              />
            </FormFieldset>

            <InviteUserPreReleaseRoleForm releases={releases} />

            <InviteUserPublicationRoleForm publications={publications} />

            <ButtonGroup className="govuk-!-margin-top-6">
              <Button type="submit">Send invite</Button>
              <ButtonText onClick={cancelHandler}>Cancel</ButtonText>
            </ButtonGroup>
          </Form>
        </FormProvider>

        <ModalConfirm
          title="User already has a more powerful role"
          confirmText="Back to form"
          showCancel={false}
          open={showDowngradeErrorModal}
          onConfirm={toggleDowngradeErrorModal.off}
          onExit={toggleDowngradeErrorModal.off}
        >
          <WarningMessage>
            This user already has a pending invite that gives them a more
            powerful role on one or more of the publications you have chosen to
            make them a Drafter on. If you want to downgrade them to Drafter,
            you will need to cancel their existing invite and invite them again.
          </WarningMessage>
        </ModalConfirm>
      </Page>
    </LoadingSpinner>
  );
}
