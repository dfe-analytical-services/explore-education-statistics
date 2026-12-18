import { useTenant } from '@common/contexts/TenantContext';
import publicationService from '@admin/services/publicationService';
import Button from '@common/components/Button';
import ButtonGroup from '@common/components/ButtonGroup';
import ButtonText from '@common/components/ButtonText';
import FormFieldTextInput from '@common/components/form/FormFieldTextInput';
import FormProvider from '@common/components/form/FormProvider';
import Form from '@common/components/form/Form';
import ModalConfirm from '@common/components/ModalConfirm';
import useToggle from '@common/hooks/useToggle';
import { Contact } from '@common/services/publicationService';
import Yup from '@common/validation/yup';
import React, { useEffect, useMemo, useRef } from 'react';
import { ObjectSchema } from 'yup';

interface FormValues {
  teamName: string;
  teamEmail: string;
  contactName: string;
  contactTelNo?: string;
}

interface Props {
  initialValues: FormValues;
  publicationId: string;
  onCancel: () => void;
  onSubmit: (nextContact: Contact) => Promise<void> | void;
}

export default function PublicationContactForm({
  initialValues,
  publicationId,
  onCancel,
  onSubmit,
}: Props) {
  const [showConfirmModal, toggleConfirmModal] = useToggle(false);
  const submitButtonRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (showConfirmModal === false) {
      submitButtonRef.current?.focus();
    }
  }, [showConfirmModal]);

  const handleSubmit = async (values: FormValues) => {
    const contact = values;

    if (!contact.contactTelNo) {
      contact.contactTelNo = undefined;
    }

    const nextContact = await publicationService.updateContact(
      publicationId,
      contact,
    );

    await onSubmit(nextContact);
  };

  const { organisation } = useTenant();
  const organisationAcronymOrName = organisation.acronym || organisation.name;
  // The brand's number is display text, e.g. "Phone: 0370 000 2288", so we'll strip out any
  // non-digits from it in order to compare it with the user's input later.
  const enquiriesTelephone = organisation.publicEnquiries?.telephone.replace(
    /\D/g,
    '',
  );

  const validationSchema = useMemo<ObjectSchema<FormValues>>(() => {
    return Yup.object({
      teamName: Yup.string().required('Enter a team name'),
      teamEmail: Yup.string()
        .required('Enter a team email')
        .email('Enter a valid team email'),
      contactName: Yup.string().required('Enter a contact name'),
      contactTelNo: Yup.string()
        .matches(/^0[0-9\s]*$/, {
          excludeEmptyString: true,
          message:
            'Contact telephone must start with a "0" and only contain numeric or whitespace characters',
        })
        // Check to make sure that the user's inputted number, when stripped of spaces, does not
        // match the also-stripped publicEnquiries number of the organisation running the service.
        .test(
          'notEnquiriesNumber',
          `Contact telephone cannot be the ${organisationAcronymOrName} enquiries number`,
          value =>
            !enquiriesTelephone ||
            !value ||
            value.replace(/\s/g, '') !== enquiriesTelephone,
        )
        .matches(/.{8,}/, {
          excludeEmptyString: true,
          message: 'Contact telephone must be 8 characters or more',
        }),
    });
  }, [enquiriesTelephone, organisationAcronymOrName]);

  return (
    <FormProvider
      initialValues={initialValues}
      validationSchema={validationSchema}
    >
      {form => {
        return (
          <>
            <Form
              id="publicationContactForm"
              onSubmit={() => toggleConfirmModal.on()}
            >
              <FormFieldTextInput<FormValues>
                name="teamName"
                label="Team name"
                className="govuk-!-width-one-half"
              />

              <FormFieldTextInput<FormValues>
                name="teamEmail"
                label="Team email"
                className="govuk-!-width-one-half"
              />

              <FormFieldTextInput<FormValues>
                name="contactName"
                label="Contact name"
                className="govuk-!-width-one-half"
              />

              <FormFieldTextInput<FormValues>
                name="contactTelNo"
                label="Contact telephone (optional)"
                className="govuk-!-width-one-half"
              />

              <ButtonGroup>
                <Button type="submit" ref={submitButtonRef}>
                  Update contact details
                </Button>
                <ButtonText onClick={onCancel}>Cancel</ButtonText>
              </ButtonGroup>
            </Form>

            {showConfirmModal && (
              <ModalConfirm
                title="Confirm contact changes"
                onConfirm={async () => {
                  await form.handleSubmit(handleSubmit)();
                }}
                onExit={toggleConfirmModal.off}
                onCancel={toggleConfirmModal.off}
                open
              >
                <p>
                  Any changes made here will appear on the public site
                  immediately.
                </p>
                <p>Are you sure you want to save the changes?</p>
              </ModalConfirm>
            )}
          </>
        );
      }}
    </FormProvider>
  );
}
