import { useTenant } from '@common/contexts/TenantContext';
import Link from '@admin/components/Link';
import Page from '@admin/components/Page';
import EducationInNumbersPageForm from '@admin/pages/education-in-numbers/components/EducationInNumbersSummaryForm';
import { educationInNumbersListRoute } from '@admin/routes/routes';
import { educationInNumbersSummaryRoute } from '@admin/routes/educationInNumbersRoutes';
import educationInNumbersService from '@admin/services/educationInNumbersService';
import React from 'react';
import { generatePath, useNavigate } from 'react-router';

const EducationInNumbersCreatePage = () => {
  const { statisticsOverviewPageTitle } = useTenant();
  const navigate = useNavigate();

  return (
    <Page
      title={`Create a new ${statisticsOverviewPageTitle} page`}
      breadcrumbs={[
        {
          name: `Manage ${statisticsOverviewPageTitle}`,
          link: educationInNumbersListRoute.fullPath,
        },
        { name: 'Create page' },
      ]}
    >
      <EducationInNumbersPageForm
        cancelButton={
          <Link unvisited to={educationInNumbersListRoute.fullPath}>
            Cancel
          </Link>
        }
        onSubmit={async values => {
          const newPage =
            await educationInNumbersService.createEducationInNumbersPage(
              values,
            );

          navigate(
            generatePath(educationInNumbersSummaryRoute.fullPath, {
              educationInNumbersPageId: newPage.id,
            }),
          );
        }}
      />
    </Page>
  );
};

export default EducationInNumbersCreatePage;
