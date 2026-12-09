import LocationFiltersForm from '@common/modules/table-tool/components/LocationFiltersForm';
import { SubjectMeta } from '@common/services/tableBuilderService';
import {
  testLocationsFlat,
  testLocationsNested,
  testSchools,
  testSchoolsWithCampuses,
} from '@common/modules/table-tool/components/__tests__/__data__/testLocationFilters.data';
import { testWizardStepProps } from '@common/modules/table-tool/components/__tests__/__data__/testWizardStepProps';
import { waitFor } from '@testing-library/dom';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import noop from 'lodash/noop';
import React from 'react';

describe('LocationFiltersForm', () => {
  test('renders flat location group options correctly', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsFlat}
        onSubmit={noop}
      />,
    );

    const countryGroup = await screen.findByRole('group', {
      name: 'Country',
      hidden: true,
    });
    const countryCheckboxes = within(countryGroup).getAllByRole('checkbox', {
      hidden: true,
    });
    expect(countryCheckboxes).toHaveLength(1);
    expect(countryCheckboxes[0]).toHaveAttribute('value', 'country-1');
    expect(countryCheckboxes[0]).toEqual(
      within(countryGroup).getByLabelText('Country 1'),
    );
    expect(countryCheckboxes[0]).not.toBeChecked();

    const localAuthorityGroup = await screen.findByRole('group', {
      name: 'Local authority',
      hidden: true,
    });
    const localAuthorityCheckboxes = within(localAuthorityGroup).getAllByRole(
      'checkbox',
      {
        hidden: true,
      },
    );
    expect(localAuthorityCheckboxes).toHaveLength(3);
    expect(localAuthorityCheckboxes[0]).toHaveAttribute(
      'value',
      'local-authority-1',
    );
    expect(localAuthorityCheckboxes[0]).toEqual(
      within(localAuthorityGroup).getByLabelText('Local authority 1'),
    );
    expect(localAuthorityCheckboxes[0]).not.toBeChecked();
    expect(localAuthorityCheckboxes[1]).toHaveAttribute(
      'value',
      'local-authority-2',
    );
    expect(localAuthorityCheckboxes[1]).toEqual(
      within(localAuthorityGroup).getByLabelText('Local authority 2'),
    );
    expect(localAuthorityCheckboxes[1]).not.toBeChecked();
    expect(localAuthorityCheckboxes[2]).toHaveAttribute(
      'value',
      'local-authority-3',
    );
    expect(localAuthorityCheckboxes[2]).toEqual(
      within(localAuthorityGroup).getByLabelText('Local authority 3'),
    );
    expect(localAuthorityCheckboxes[2]).not.toBeChecked();

    const regionGroup = await screen.findByRole('group', {
      name: 'Region',
      hidden: true,
    });
    const regionCheckboxes = within(regionGroup).getAllByRole('checkbox', {
      hidden: true,
    });
    expect(regionCheckboxes).toHaveLength(2);
    expect(regionCheckboxes[0]).toHaveAttribute('value', 'region-1');
    expect(regionCheckboxes[0]).toEqual(
      within(regionGroup).getByLabelText('Region 1'),
    );
    expect(regionCheckboxes[0]).not.toBeChecked();
    expect(regionCheckboxes[1]).toHaveAttribute('value', 'region-2');
    expect(regionCheckboxes[1]).toEqual(
      within(regionGroup).getByLabelText('Region 2'),
    );
    expect(regionCheckboxes[1]).not.toBeChecked();
  });

  test('renders nested location group options correctly', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsNested}
        onSubmit={noop}
      />,
    );

    const countryGroup = await screen.findByRole('group', {
      name: 'Country',
      hidden: true,
    });
    const countryCheckboxes = within(countryGroup).getAllByRole('checkbox', {
      hidden: true,
    });
    expect(countryCheckboxes).toHaveLength(1);
    expect(countryCheckboxes[0]).toHaveAttribute('value', 'country-1');
    expect(countryCheckboxes[0]).toEqual(
      within(countryGroup).getByLabelText('Country 1'),
    );
    expect(countryCheckboxes[0]).not.toBeChecked();

    const localAuthorityGroup = within(
      await screen.findByRole('group', {
        name: 'Local authority',
        hidden: true,
      }),
    );

    const region1Group = within(
      localAuthorityGroup.getByRole('group', {
        name: 'Region 1',
        hidden: true,
      }),
    );

    const region1Checkboxes = region1Group.getAllByRole('checkbox', {
      hidden: true,
    });
    expect(region1Checkboxes).toHaveLength(2);
    expect(region1Checkboxes[0]).toHaveAttribute('value', 'local-authority-1');
    expect(region1Checkboxes[0]).toEqual(
      region1Group.getByLabelText('Local authority 1'),
    );
    expect(region1Checkboxes[0]).not.toBeChecked();

    expect(region1Checkboxes[1]).toHaveAttribute('value', 'local-authority-2');
    expect(region1Checkboxes[1]).toEqual(
      region1Group.getByLabelText('Local authority 2'),
    );
    expect(region1Checkboxes[1]).not.toBeChecked();

    const region2Group = within(
      localAuthorityGroup.getByRole('group', {
        name: 'Region 2',
        hidden: true,
      }),
    );

    const region2Checkboxes = region2Group.getAllByRole('checkbox', {
      hidden: true,
    });
    expect(region2Checkboxes).toHaveLength(2);
    expect(region2Checkboxes[0]).toHaveAttribute('value', 'local-authority-3');
    expect(region2Checkboxes[0]).toEqual(
      region2Group.getByLabelText('Local authority 3'),
    );
    expect(region2Checkboxes[0]).not.toBeChecked();

    expect(region2Checkboxes[1]).toHaveAttribute('value', 'local-authority-4');
    expect(region2Checkboxes[1]).toEqual(
      region2Group.getByLabelText('Local authority 4'),
    );
  });

  test('does not render school location group options by default', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testSchools}
        onSubmit={noop}
      />,
    );

    const schoolCheckboxes = screen.queryAllByRole('checkbox', {});
    expect(schoolCheckboxes).toHaveLength(0);

    expect(
      await screen.findByText(
        'Search by school name or unique reference number (URN), and select at least one option before continuing to the next step.',
      ),
    ).toBeInTheDocument();
  });

  test('renders school location group options as a flat list with urn and LA when there are search results', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testSchools}
        onSubmit={noop}
      />,
    );

    const searchInput = await screen.findByLabelText(/Search options/);

    await userEvent.type(searchInput, 'school');

    expect(await screen.findByText('Select all 3 options')).toBeInTheDocument();

    const schoolGroup = within(
      await screen.findByRole('group', {
        name: 'Schools',
      }),
    );

    const schoolCheckboxes = schoolGroup.getAllByRole('checkbox');
    expect(schoolCheckboxes).toHaveLength(3);

    expect(schoolCheckboxes[0]).toHaveAttribute('value', 'school-id-1');
    expect(schoolCheckboxes[0]).toEqual(schoolGroup.getByLabelText('School 1'));
    expect(
      schoolGroup.getByText('URN: 000001; Local Authority: LA 1'),
    ).toHaveAttribute(
      'id',
      'locationFiltersForm-locations-school-options-school-id-1-item-hint',
    );
    expect(schoolCheckboxes[0]).not.toBeChecked();

    expect(schoolCheckboxes[1]).toHaveAttribute('value', 'school-id-2');
    expect(schoolCheckboxes[1]).toEqual(schoolGroup.getByLabelText('School 2'));
    expect(
      schoolGroup.getByText('URN: 000002; Local Authority: LA 1'),
    ).toHaveAttribute(
      'id',
      'locationFiltersForm-locations-school-options-school-id-2-item-hint',
    );
    expect(schoolCheckboxes[1]).not.toBeChecked();

    expect(schoolCheckboxes[2]).toHaveAttribute('value', 'school-id-3');
    expect(schoolCheckboxes[2]).toEqual(schoolGroup.getByLabelText('School 3'));
    expect(
      schoolGroup.getByText('URN: 000003; Local Authority: LA 2'),
    ).toHaveAttribute(
      'id',
      'locationFiltersForm-locations-school-options-school-id-3-item-hint',
    );
    expect(schoolCheckboxes[2]).not.toBeChecked();
  });

  test('selecting options shows the number of selected options for each location group', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsFlat}
        onSubmit={noop}
      />,
    );

    await userEvent.click(await screen.findByLabelText('Local authority 2'));

    const countrySection = within(
      await screen.findByTestId('locations-country-accordion'),
    );
    const localAuthoritySection = within(
      await screen.findByTestId('locations-localAuthority-accordion'),
    );
    const regionSection = within(
      await screen.findByTestId('locations-region-accordion'),
    );

    expect(localAuthoritySection.getByText('1 selected')).toBeInTheDocument();

    await userEvent.click(await screen.findByLabelText('Local authority 3'));
    await userEvent.click(await screen.findByLabelText('Country 1'));
    await userEvent.click(await screen.findByLabelText('Region 2'));

    expect(localAuthoritySection.getByText('2 selected')).toBeInTheDocument();
    expect(countrySection.getByText('1 selected')).toBeInTheDocument();
    expect(regionSection.getByText('1 selected')).toBeInTheDocument();
  });

  test('selecting options shows the number of selected options for each location group (with nested groups)', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsNested}
        onSubmit={noop}
      />,
    );

    const countrySection = within(
      await screen.findByTestId('locations-country-accordion'),
    );
    const localAuthoritySection = within(
      await screen.findByTestId('locations-localAuthority-accordion'),
    );

    await userEvent.click(await screen.findByLabelText('Local authority 2'));

    expect(localAuthoritySection.getByText('1 selected')).toBeInTheDocument();

    await userEvent.click(await screen.findByLabelText('Local authority 3'));
    await userEvent.click(await screen.findByLabelText('Country 1'));

    expect(localAuthoritySection.getByText('2 selected')).toBeInTheDocument();
    expect(countrySection.getByText('1 selected')).toBeInTheDocument();
  });

  test('shows validation errors if no location is selected', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsFlat}
        onSubmit={noop}
      />,
    );

    await userEvent.click(
      await screen.findByRole('button', {
        name: 'Next step',
      }),
    );

    expect(
      await screen.findByRole('link', {
        name: 'Select at least one location',
      }),
    ).toBeInTheDocument();
  });

  test('only the correct checkboxes are selected from initial values', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsFlat}
        onSubmit={noop}
        initialValues={['region-2', 'local-authority-1', 'local-authority-3']}
      />,
    );

    expect(await screen.findByLabelText('Local authority 1')).toBeChecked();
    expect(await screen.findByLabelText('Local authority 3')).toBeChecked();
    expect(await screen.findByLabelText('Region 2')).toBeChecked();

    expect(await screen.findByLabelText('Country 1')).not.toBeChecked();
    expect(await screen.findByLabelText('Local authority 2')).not.toBeChecked();
    expect(await screen.findByLabelText('Region 1')).not.toBeChecked();
  });

  test('only the correct checkboxes (in nested groups) are selected from initial values', async () => {
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsNested}
        onSubmit={noop}
        initialValues={['local-authority-1', 'local-authority-3']}
      />,
    );

    expect(await screen.findByLabelText('Local authority 1')).toBeChecked();
    expect(await screen.findByLabelText('Local authority 3')).toBeChecked();

    expect(await screen.findByLabelText('Country 1')).not.toBeChecked();
    expect(await screen.findByLabelText('Local authority 2')).not.toBeChecked();
    expect(await screen.findByLabelText('Local authority 4')).not.toBeChecked();
  });

  test('automatically selects the option and expands the group if only one location available', async () => {
    const testSingleLocation: SubjectMeta['locations'] = {
      country: {
        legend: 'Country',
        options: [
          {
            id: 'country-1',
            label: 'Country 1',
            value: 'country-1',
          },
        ],
      },
    };

    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testSingleLocation}
        onSubmit={noop}
      />,
    );

    const countrySection = within(
      await screen.findByTestId('locations-country-accordion'),
    );
    expect(countrySection.getByText('1 selected')).toBeInTheDocument();

    const country = within(
      await screen.findByRole('group', { name: 'Country' }),
    );

    const checkboxes = country.getAllByRole('checkbox');

    expect(checkboxes).toHaveLength(1);

    expect(country.getByLabelText('Country 1')).toEqual(checkboxes[0]);
    expect(country.getByLabelText('Country 1')).toBeVisible();
    expect(country.getByLabelText('Country 1')).toBeChecked();
  });

  test('automatically selects the option and expands the nested group if only one location available', async () => {
    const testSingleLocationNested: SubjectMeta['locations'] = {
      localAuthority: {
        legend: 'Local authority',
        options: [
          {
            label: 'Region 1',
            value: 'region-1',
            level: 'Region',
            options: [
              {
                id: 'local-authority-1',
                label: 'Local authority 1',
                value: 'local-authority-1',
              },
            ],
          },
        ],
      },
    };

    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testSingleLocationNested}
        onSubmit={noop}
      />,
    );

    const localAuthoritySection = within(
      await screen.findByTestId('locations-localAuthority-accordion'),
    );

    expect(
      await localAuthoritySection.findByText('1 selected'),
    ).toBeInTheDocument();

    const localAuthority = within(
      await screen.findByRole('group', { name: 'Local authority' }),
    );

    const checkboxes = await localAuthority.findAllByRole('checkbox');

    expect(checkboxes).toHaveLength(1);

    expect(await localAuthority.findByLabelText('Local authority 1')).toEqual(
      checkboxes[0],
    );
    expect(
      await localAuthority.findByLabelText('Local authority 1'),
    ).toBeChecked();
  });

  test('clicking `Next step` calls `onSubmit` with correct values', async () => {
    const handleSubmit = jest.fn();
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsFlat}
        onSubmit={handleSubmit}
      />,
    );

    await userEvent.click(await screen.findByLabelText('Local authority 3'));
    await userEvent.click(await screen.findByLabelText('Region 1'));

    await userEvent.click(
      await screen.findByRole('button', { name: 'Next step' }),
    );

    const expected = {
      locationIds: ['local-authority-3', 'region-1'],
    };

    await waitFor(() => {
      expect(handleSubmit).toHaveBeenCalledTimes(1);
      expect(handleSubmit).toHaveBeenCalledWith(expected);
    });
  });

  test('clicking `Next step` calls `onSubmit` with correct values for nested groups', async () => {
    const handleSubmit = jest.fn();
    render(
      <LocationFiltersForm
        {...testWizardStepProps}
        stepHeading="Choose locations"
        options={testLocationsNested}
        onSubmit={handleSubmit}
      />,
    );

    await userEvent.click(await screen.findByLabelText('Local authority 1'));
    await userEvent.click(await screen.findByLabelText('Local authority 3'));
    await userEvent.click(await screen.findByLabelText('Country 1'));

    await userEvent.click(
      await screen.findByRole('button', { name: 'Next step' }),
    );

    const expected = {
      locationIds: ['country-1', 'local-authority-1', 'local-authority-3'],
    };

    await waitFor(() => {
      expect(handleSubmit).toHaveBeenCalledTimes(1);
      expect(handleSubmit).toHaveBeenCalledWith(expected);
    });
  });
  describe('schools with campuses', () => {
    test('renders every school with its URN and LA, without a separate campus group', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={noop}
        />,
      );

      const schoolGroup = await screen.findByRole('group', {
        name: 'Schools',
        hidden: true,
      });
      const checkboxes = within(schoolGroup).getAllByRole('checkbox', {
        hidden: true,
      });
      expect(checkboxes).toHaveLength(3);
      expect(checkboxes[0]).toHaveAttribute('value', 'school-id-1');
      expect(checkboxes[0]).toHaveAccessibleDescription(
        'URN: 000001; Local Authority: LA 1',
      );
      expect(checkboxes[2]).toHaveAccessibleDescription(
        'URN: 000003; Local Authority: LA 2',
      );

      expect(
        screen.queryByRole('group', { name: 'Campuses', hidden: true }),
      ).not.toBeInTheDocument();

      // Campuses are hidden until shown
      expect(
        within(schoolGroup).queryByLabelText('Main Site'),
      ).not.toBeInTheDocument();
      expect(
        within(schoolGroup).getByRole('button', {
          name: 'Show campuses for School 1',
          hidden: true,
        }),
      ).toBeInTheDocument();
      expect(
        within(schoolGroup).getByRole('button', {
          name: 'Show campus for School 3',
          hidden: true,
        }),
      ).toBeInTheDocument();
      // School 2 has no campuses
      expect(
        within(schoolGroup).queryByRole('button', {
          name: /for School 2/,
          hidden: true,
        }),
      ).not.toBeInTheDocument();
    });

    test('shows and hides campuses with their campus codes', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={noop}
        />,
      );

      await userEvent.click(
        await screen.findByRole('button', {
          name: 'Show campuses for School 1',
          hidden: true,
        }),
      );

      const campuses = within(
        screen.getByTestId('School 1 campuses'),
      ).getAllByRole('checkbox', { hidden: true });
      expect(campuses).toHaveLength(3);
      expect(campuses[0]).toHaveAttribute('value', 'campus-id-1');
      expect(campuses[0]).toHaveAccessibleName('Main Site');
      expect(campuses[0]).toHaveAccessibleDescription('Campus code: M0000101');
      // Campus labels are not suffixed with their code
      expect(campuses[2]).toHaveAccessibleName('Unassigned students');

      // Showing campuses doesn't select the school
      expect(screen.getByLabelText('School 1')).not.toBeChecked();

      await userEvent.click(
        screen.getByRole('button', {
          name: 'Hide campuses for School 1',
          hidden: true,
        }),
      );

      expect(screen.queryByTestId('School 1 campuses')).not.toBeInTheDocument();
    });

    test('searching by campus name shows the matching campuses under their school', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={noop}
        />,
      );

      await userEvent.type(
        await screen.findByLabelText('Search options for Schools'),
        'north',
      );

      await waitFor(() => {
        expect(screen.queryByLabelText('School 2')).not.toBeInTheDocument();
      });

      expect(screen.getByLabelText('School 1')).toBeInTheDocument();
      const campuses = within(
        screen.getByTestId('School 1 campuses'),
      ).getAllByRole('checkbox', { hidden: true });
      expect(campuses).toHaveLength(1);
      expect(campuses[0]).toHaveAccessibleName('North Campus');

      await userEvent.click(
        screen.getByRole('button', {
          name: 'Show all campuses (3) for School 1',
          hidden: true,
        }),
      );

      expect(
        within(screen.getByTestId('School 1 campuses')).getAllByRole(
          'checkbox',
          { hidden: true },
        ),
      ).toHaveLength(3);
    });

    test('clicking `Next step` calls `onSubmit` with selected schools and campuses', async () => {
      const handleSubmit = jest.fn();
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={handleSubmit}
        />,
      );

      await userEvent.click(await screen.findByLabelText('School 3'));
      await userEvent.click(
        screen.getByRole('button', {
          name: 'Show campuses for School 1',
          hidden: true,
        }),
      );
      await userEvent.click(screen.getByLabelText('North Campus'));

      expect(screen.getByTestId('locations.school-count')).toHaveTextContent(
        '2 selected',
      );

      await userEvent.click(
        await screen.findByRole('button', { name: 'Next step' }),
      );

      await waitFor(() => {
        expect(handleSubmit).toHaveBeenCalledTimes(1);
        expect(handleSubmit).toHaveBeenCalledWith({
          locationIds: ['school-id-3', 'campus-id-2'],
        });
      });
    });

    test('selects initial school and campus values', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          initialValues={['school-id-1', 'campus-id-4']}
          onSubmit={noop}
        />,
      );

      expect(await screen.findByLabelText('School 1')).toBeChecked();
      expect(screen.getByLabelText('School 3')).not.toBeChecked();

      // The selected campus is shown without its parent being selected
      expect(
        screen.getByRole('button', {
          name: 'Hide campus for School 3',
          hidden: true,
        }),
      ).toHaveAttribute('aria-expanded', 'true');
      expect(screen.getByLabelText('Unassigned students')).toBeChecked();

      // School 1 has no selected campuses, so they stay hidden
      expect(screen.queryByTestId('School 1 campuses')).not.toBeInTheDocument();
    });

    test('shows and selects a campus from a search result with only its location ID', async () => {
      const handleSubmit = jest.fn();

      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          initialValues={['campus-id-2']}
          onSubmit={handleSubmit}
        />,
      );

      const campuses = within(
        await screen.findByTestId('School 1 campuses'),
      ).getAllByRole('checkbox', { hidden: true });
      expect(campuses).toHaveLength(3);
      expect(
        within(screen.getByTestId('School 1 campuses')).getByRole('checkbox', {
          checked: true,
          hidden: true,
        }),
      ).toHaveAttribute('value', 'campus-id-2');
      expect(screen.getByLabelText('School 1')).not.toBeChecked();
      expect(screen.getByTestId('locations.school-count')).toHaveTextContent(
        '1 selected',
      );

      await userEvent.click(
        screen.getByRole('button', { name: 'Next step', hidden: true }),
      );

      await waitFor(() => {
        expect(handleSubmit).toHaveBeenCalledWith({
          locationIds: ['campus-id-2'],
        });
      });
    });

    test('opens the school group when it is the only visible location group', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={noop}
        />,
      );

      expect(
        within(
          await screen.findByTestId('locations-school-accordion'),
        ).getByTestId('filter-accordion-button'),
      ).toHaveAttribute('aria-expanded', 'true');
    });

    test('hides the matching campuses of a search result', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={testSchoolsWithCampuses}
          onSubmit={noop}
        />,
      );

      await userEvent.type(
        await screen.findByLabelText('Search options for Schools'),
        'north',
      );

      await waitFor(() => {
        expect(screen.getByTestId('School 1 campuses')).toBeInTheDocument();
      });

      const hideButton = screen.getByRole('button', {
        name: 'Hide campuses for School 1',
        hidden: true,
      });
      expect(hideButton).toHaveAttribute('aria-expanded', 'true');

      await userEvent.click(hideButton);

      expect(screen.queryByTestId('School 1 campuses')).not.toBeInTheDocument();
      expect(
        screen.getByRole('button', {
          name: 'Show campuses for School 1',
          hidden: true,
        }),
      ).toHaveAttribute('aria-expanded', 'false');
      expect(
        screen.queryByRole('button', {
          name: /Show all campuses/,
          hidden: true,
        }),
      ).not.toBeInTheDocument();
    });

    test('keeps the campuses of a renamed school with the matching name', async () => {
      render(
        <LocationFiltersForm
          {...testWizardStepProps}
          stepHeading="Choose locations"
          options={{
            school: {
              legend: 'Schools',
              options: [
                { id: 'school-id-1', label: 'School 1', value: '000001' },
                {
                  id: 'school-id-1-new',
                  label: 'School 1 New',
                  value: '000001',
                },
              ],
            },
            campus: {
              legend: 'Campuses',
              options: [
                {
                  label: 'School 1',
                  level: 'school',
                  value: '000001',
                  options: [
                    {
                      id: 'campus-id-1',
                      label: 'Main Site',
                      value: 'M0000101',
                    },
                  ],
                },
                {
                  label: 'School 1 New',
                  level: 'school',
                  value: '000001',
                  options: [
                    { id: 'campus-id-2', label: 'New Site', value: 'C0000102' },
                  ],
                },
              ],
            },
          }}
          onSubmit={noop}
        />,
      );

      await userEvent.click(
        await screen.findByRole('button', {
          name: 'Show campus for School 1',
          hidden: true,
        }),
      );
      await userEvent.click(
        screen.getByRole('button', {
          name: 'Show campus for School 1 New',
          hidden: true,
        }),
      );

      const oldNameCampuses = within(
        screen.getByTestId('School 1 campuses'),
      ).getAllByRole('checkbox', { hidden: true });
      expect(oldNameCampuses).toHaveLength(1);
      expect(oldNameCampuses[0]).toHaveAccessibleName('Main Site');

      const newNameCampuses = within(
        screen.getByTestId('School 1 New campuses'),
      ).getAllByRole('checkbox', { hidden: true });
      expect(newNameCampuses).toHaveLength(1);
      expect(newNameCampuses[0]).toHaveAccessibleName('New Site');
    });
  });
});
