import CollapsibleList from '@common/components/CollapsibleList';
import SummaryList from '@common/components/SummaryList';
import SummaryListItem from '@common/components/SummaryListItem';
import WizardStepSummary from '@common/modules/table-tool/components/WizardStepSummary';
import WizardStepHeading from '@common/modules/table-tool/components/WizardStepHeading';
import LocationFiltersForm, {
  LocationFiltersFormProps,
} from '@common/modules/table-tool/components/LocationFiltersForm';
import getCampusOptionsByParent, {
  campusLevelKey,
  getCampusParentKey,
  hasNestedCampuses,
} from '@common/modules/table-tool/utils/getCampusOptionsByParent';
import {
  LocationLeafOption,
  LocationOption,
} from '@common/services/tableBuilderService';
import sortBy from 'lodash/sortBy';
import React, { useMemo, useState } from 'react';

interface SelectedOption {
  option: LocationOption;
  label?: string;
  campuses?: LocationLeafOption[];
}

interface SelectedLevel {
  legend: string;
  options: SelectedOption[];
}

interface Props extends LocationFiltersFormProps {
  stepTitle: string;
}

export default function LocationStep(stepProps: Props) {
  const {
    initialValues = [],
    isActive,
    options,
    stepTitle,
    onSubmit,
  } = stepProps;

  const [selectedLocationIds, setSelectedLocationIds] =
    useState<string[]>(initialValues);

  const selectedLocations = useMemo<SelectedLevel[]>(() => {
    if (!selectedLocationIds.length) {
      return [];
    }

    const showCampusesWithParents = hasNestedCampuses(options);
    const campusOptionsByParent = showCampusesWithParents
      ? getCampusOptionsByParent(options)
      : {};

    return Object.entries(options).reduce<SelectedLevel[]>(
      (acc, [levelKey, level]) => {
        if (showCampusesWithParents && levelKey === campusLevelKey) {
          return acc;
        }

        const opts = level.options[0].options
          ? level.options.flatMap(option => option.options ?? [])
          : level.options;

        const campusesByParent = campusOptionsByParent[levelKey];

        const selectedOptions = opts.reduce<SelectedOption[]>((acc2, opt) => {
          const isSelected = !!opt?.id && selectedLocationIds.includes(opt.id);

          if (!campusesByParent) {
            if (isSelected) {
              acc2.push({ option: opt });
            }
            return acc2;
          }

          // Show parents with their reference number and any selected campuses
          const selectedCampuses = (
            campusesByParent[getCampusParentKey(opt)] ?? []
          ).filter(
            campus => campus.id && selectedLocationIds.includes(campus.id),
          );

          if (isSelected || selectedCampuses.length) {
            acc2.push({
              option: opt,
              label: `${opt.label} (${opt.value})`,
              campuses: selectedCampuses,
            });
          }
          return acc2;
        }, []);

        if (selectedOptions.length) {
          acc.push({
            legend: level.legend,
            options: selectedOptions,
          });
        }

        return acc;
      },
      [],
    );
  }, [options, selectedLocationIds]);

  const stepHeading = (
    <WizardStepHeading {...stepProps} fieldsetHeading>
      {stepTitle}
    </WizardStepHeading>
  );

  if (!isActive) {
    return (
      <WizardStepSummary {...stepProps} goToButtonText="Edit locations">
        {stepHeading}
        <SummaryList noBorder>
          {selectedLocations.map(level => {
            return (
              <SummaryListItem term={level.legend} key={level.legend}>
                <CollapsibleList
                  id="locationsList"
                  itemName="location"
                  itemNamePlural="locations"
                >
                  {sortBy(level.options, ['option.label']).map(
                    ({ option, label, campuses }) => (
                      <li key={option.value}>
                        {label ?? option.label}
                        {campuses && campuses.length > 0 && (
                          <ul
                            className="govuk-list govuk-list--bullet govuk-!-margin-top-1"
                            data-testid={`${option.label} selected campuses`}
                          >
                            {sortBy(campuses, ['label']).map(campus => (
                              <li key={campus.value}>
                                {`${campus.label} (${campus.value})`}
                              </li>
                            ))}
                          </ul>
                        )}
                      </li>
                    ),
                  )}
                </CollapsibleList>
              </SummaryListItem>
            );
          })}
        </SummaryList>
      </WizardStepSummary>
    );
  }

  return (
    <LocationFiltersForm
      {...stepProps}
      stepHeading={stepHeading}
      onSubmit={async values => {
        setSelectedLocationIds(values.locationIds);
        await onSubmit(values);
      }}
    />
  );
}
