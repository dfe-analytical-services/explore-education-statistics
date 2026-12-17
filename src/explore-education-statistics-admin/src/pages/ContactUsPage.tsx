import { useTenant } from '@common/contexts/TenantContext';
import ContactEmailLink from '@admin/components/ContactEmailLink';
import Page from '@admin/components/Page';
import React from 'react';
import FeedbackSection from '@common/components/FeedbackSection';

function ContactUsPage() {
  const { service, headOfProfession, freedomOfInformationUrl } = useTenant();

  return (
    <Page
      title={`Contact ${service.nameMidSentence}`}
      breadcrumbs={[{ name: 'Contact' }]}
    >
      <div className="govuk-grid-row">
        <div className="govuk-grid-column-two-thirds">
          <section>
            <h2 className="govuk-heading-m">General enquiries</h2>
            <p>
              If you need help and support using the service or have any general
              questions about {service.subjectMidSentence} statistics and data
              contact:
            </p>

            <h3 className="govuk-heading-s">
              {service.nameStartSentence} team
            </h3>

            <p>
              Email: <ContactEmailLink />
            </p>
          </section>

          <section className="govuk-section-break--xl">
            <h2 className="govuk-heading-m">Data and methodology enquiries</h2>
            <p>
              If you have a question about the data or methods used in a
              specific set of our statistics contact the team or statistician
              listed within the ‘Contact us’ section of the relevant page.
            </p>
          </section>

          {headOfProfession && (
            <section className="govuk-section-break--xl">
              <h2 className="govuk-heading-m">Statistical policy enquiries</h2>
              <p>
                If you have a question about statistical policies such as about
                the Code of Practice, revisions and confidentiality contact:
              </p>
              <h3 className="govuk-heading-s">{headOfProfession.title}</h3>
              <p>
                Email:{' '}
                <a href={`mailto:${headOfProfession.email}`}>
                  {headOfProfession.email}
                </a>
              </p>
            </section>
          )}

          {freedomOfInformationUrl && (
            <section className="govuk-section-break--xl">
              <h2 className="govuk-heading-m">
                Freedom of information (FOI) requests
              </h2>
              <p>
                If you want access to data or statistics which are not available
                within this service submit a{' '}
                <a href={freedomOfInformationUrl}>
                  freedom of information (FOI) request
                </a>
                .
              </p>
            </section>
          )}

          <section className="govuk-section-break--xl">
            <h2 className="govuk-heading-m">Provide us with feedback</h2>
            <FeedbackSection />
          </section>
        </div>
      </div>
    </Page>
  );
}

export default ContactUsPage;
