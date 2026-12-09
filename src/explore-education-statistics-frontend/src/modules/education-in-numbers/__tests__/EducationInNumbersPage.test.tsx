import React from 'react';
import render from '@common-test/render';
import { screen, within } from '@testing-library/react';
import EducationInNumbersPage from '@frontend/modules/education-in-numbers/EducationInNumbersPage';
import {
  EinNavItem,
  EinPage,
} from '@frontend/services/educationInNumbersService';

describe('EducationInNumbersPage', () => {
  const testNavItemList: EinNavItem[] = [
    {
      order: 0,
      title: 'Statistics overview',
      slug: undefined,
    },
    {
      order: 1,
      title: 'Attendance',
      slug: 'attendance',
    },
  ];

  const testPageData: EinPage = {
    id: 'root-id',
    title: 'Statistics overview',
    slug: undefined,
    description: 'Page description',
    published: '2023-08-29T10:00:00Z',
    content: [
      {
        id: 'section1-id',
        heading: 'Section 1',
        order: 0,
        content: [
          {
            id: 'block1-id',
            order: 0,
            type: 'HtmlBlock',
            body: '<p>Content 1</p>',
          },
        ],
      },
      {
        id: 'section2-id',
        heading: 'Section 2',
        order: 1,
        content: [
          {
            id: 'block2-id',
            order: 1,
            type: 'HtmlBlock',
            body: '<p>Content 2</p>',
          },
        ],
      },
    ],
  };

  test('renders the EiN root page correctly', () => {
    render(
      <EducationInNumbersPage
        pageData={testPageData}
        educationInNumbersPageList={testNavItemList}
      />,
    );

    expect(
      screen.getByRole('heading', { name: 'Statistics overview', level: 1 }),
    ).toBeInTheDocument();

    const breadcrumbs = within(
      screen.getByRole('navigation', { name: 'Breadcrumb' }),
    ).getAllByRole('listitem');
    expect(breadcrumbs).toHaveLength(2);
    expect(breadcrumbs[0]).toHaveTextContent('Home');
    expect(breadcrumbs[1]).toHaveTextContent('Statistics overview');
    expect(within(breadcrumbs[1]).queryByRole('link')).not.toBeInTheDocument();

    expect(
      screen.getByRole('navigation', { name: 'In this section' }),
    ).toBeInTheDocument();

    const contentSections = screen.getAllByTestId('ein-content-section');
    expect(contentSections).toHaveLength(2);
    expect(
      within(contentSections[0]).getByRole('heading', {
        name: 'Section 1',
        level: 2,
      }),
    );
    expect(
      within(contentSections[1]).getByRole('heading', {
        name: 'Section 2',
        level: 2,
      }),
    );
  });

  test('renders the EiN sub page correctly', () => {
    render(
      <EducationInNumbersPage
        pageData={{
          ...testPageData,
          id: 'attendance-id',
          title: 'Attendance page',
          slug: 'attendance',
        }}
        educationInNumbersPageList={testNavItemList}
      />,
    );

    const breadcrumbs = within(
      screen.getByRole('navigation', { name: 'Breadcrumb' }),
    ).getAllByRole('listitem');
    expect(breadcrumbs).toHaveLength(3);
    expect(breadcrumbs[0]).toHaveTextContent('Home');
    expect(
      within(breadcrumbs[1]).getByRole('link', { name: 'Statistics overview' }),
    ).toHaveAttribute('href', '/education-in-numbers');
    expect(breadcrumbs[2]).toHaveTextContent('Attendance page');

    expect(
      screen.getByRole('heading', { name: 'Attendance page', level: 1 }),
    ).toBeInTheDocument();
  });

  test('renders the EiN sub page without a top-level breadcrumb if the top-level page is not in the list', () => {
    render(
      <EducationInNumbersPage
        pageData={{
          ...testPageData,
          id: 'attendance-id',
          title: 'Attendance page',
          slug: 'attendance',
        }}
        educationInNumbersPageList={testNavItemList.filter(page => page.slug)}
      />,
    );

    const breadcrumbs = within(
      screen.getByRole('navigation', { name: 'Breadcrumb' }),
    ).getAllByRole('listitem');
    expect(breadcrumbs).toHaveLength(2);
    expect(breadcrumbs[0]).toHaveTextContent('Home');
    expect(breadcrumbs[1]).toHaveTextContent('Attendance page');
  });
});
