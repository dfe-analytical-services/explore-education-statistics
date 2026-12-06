import ButtonText from '@common/components/ButtonText';
import Tag from '@common/components/Tag';
import VisuallyHidden from '@common/components/VisuallyHidden';
import FormCheckbox from '@common/components/form/FormCheckbox';
import FormFieldset from '@common/components/form/FormFieldset';
import FormTextSearchInput from '@common/components/form/FormTextSearchInput';
import styles from '@common/components/form/FormFieldCheckboxParentChildMenu.module.scss';
import { getDefaultSelectAllText } from '@common/components/form/FormCheckboxGroup';
import FilterAccordion from '@common/modules/table-tool/components/FilterAccordion';
import naturalOrderBy from '@common/utils/array/naturalOrderBy';
import get from 'lodash/get';
import without from 'lodash/without';
import uniq from 'lodash/uniq';
import React, { useEffect, useMemo, useState } from 'react';
import { useFormContext, useWatch } from 'react-hook-form';

export interface ChildCheckboxOption {
  label: string;
  value: string;
  hint?: string;
}

export interface ParentCheckboxOption extends ChildCheckboxOption {
  options?: ChildCheckboxOption[];
}

interface Props {
  /**
   * Name of the field for the selected children e.g. `locations.campus`.
   */
  childName: string;
  childLabel: string;
  childLabelPlural: string;
  disabled?: boolean;
  id: string;
  legend: string;
  open?: boolean;
  options: ParentCheckboxOption[];
  /**
   * Name of the field for the selected parents e.g. `locations.school`.
   */
  parentName: string;
  searchHelpText?: string;
}

/**
 * A checkbox menu where each parent option can have child options,
 * which can be shown and hidden separately from checking the parent.
 *
 * Parents and children are selected separately, so their values
 * are stored in different fields.
 */
export default function FormFieldCheckboxParentChildMenu({
  childName,
  childLabel,
  childLabelPlural,
  disabled = false,
  id,
  legend,
  open: defaultOpen = false,
  options,
  parentName,
  searchHelpText,
}: Props) {
  const {
    formState: { errors },
    setValue,
  } = useFormContext();

  const watchedParents: string[] | undefined = useWatch({ name: parentName });
  const watchedChildren: string[] | undefined = useWatch({ name: childName });
  const selectedParents = useMemo(() => watchedParents ?? [], [watchedParents]);
  const selectedChildren = useMemo(
    () => watchedChildren ?? [],
    [watchedChildren],
  );

  const [open, setOpen] = useState(defaultOpen);
  const [searchTerm, setSearchTerm] = useState('');
  const [expanded, setExpanded] = useState<string[]>([]);

  useEffect(() => {
    if (!open && (get(errors, parentName) || get(errors, childName))) {
      setOpen(true);
    }
  }, [errors, childName, parentName, open]);

  const sortedOptions = useMemo(
    () => naturalOrderBy(options, ['label']),
    [options],
  );

  const visibleOptions = useMemo(() => {
    const term = searchTerm.trim().toLowerCase();

    return sortedOptions.reduce<
      {
        option: ParentCheckboxOption;
        matchingChildren?: ChildCheckboxOption[];
      }[]
    >((acc, option) => {
      if (!term) {
        acc.push({ option });
        return acc;
      }

      const matches = (opt: ChildCheckboxOption) =>
        opt.label.toLowerCase().includes(term) ||
        !!opt.hint?.toLowerCase().includes(term);

      const matchingChildren = option.options?.filter(matches) ?? [];

      if (matches(option) || selectedParents.includes(option.value)) {
        acc.push({
          option,
          matchingChildren: matchingChildren.length
            ? matchingChildren
            : undefined,
        });
      } else if (matchingChildren.length) {
        acc.push({ option, matchingChildren });
      }

      return acc;
    }, []);
  }, [searchTerm, selectedParents, sortedOptions]);

  const updateValues = (name: string, values: string[]) => {
    setValue(name, values, {
      shouldDirty: true,
      shouldTouch: true,
      shouldValidate: true,
    });
  };

  const toggleValue = (name: string, values: string[], value: string) => {
    updateValues(
      name,
      values.includes(value) ? without(values, value) : [...values, value],
    );
  };

  const toggleExpanded = (value: string) => {
    setExpanded(current =>
      current.includes(value) ? without(current, value) : [...current, value],
    );
  };

  const visibleParentValues = visibleOptions.map(({ option }) => option.value);
  const isAllChecked =
    visibleParentValues.length > 0 &&
    visibleParentValues.every(value => selectedParents.includes(value));

  const selectedCount = selectedParents.length + selectedChildren.length;

  const renderChildren = (
    parent: ParentCheckboxOption,
    children: ChildCheckboxOption[],
  ) => (
    <div
      className={`govuk-checkboxes govuk-checkboxes--small ${styles.children}`}
      id={`${id}-${parent.value}-children`}
      data-testid={`${parent.label} ${childLabelPlural.toLowerCase()}`}
    >
      {naturalOrderBy(children, ['label']).map(child => (
        <FormCheckbox
          key={child.value}
          id={`${id}-${child.value}`}
          name={childName}
          label={child.label}
          hint={child.hint}
          value={child.value}
          disabled={disabled}
          checked={selectedChildren.includes(child.value)}
          onChange={() => toggleValue(childName, selectedChildren, child.value)}
        />
      ))}
    </div>
  );

  return (
    <FilterAccordion
      id={`${id}-options`}
      open={open}
      label={legend}
      labelAfter={
        selectedCount > 0 ? (
          <Tag
            className="govuk-!-margin-left-2 govuk-!-font-size-16"
            testId={`${parentName}-count`}
          >
            <span className="govuk-visually-hidden"> - </span>
            {selectedCount} selected
          </Tag>
        ) : null
      }
      testId={`${id}-accordion`}
    >
      <FormFieldset id={id} legend={legend} legendHidden useFormId={false}>
        <FormTextSearchInput
          id={`${id}-search`}
          name={`${parentName}-search`}
          label={
            <>
              Search options
              <VisuallyHidden>{` for ${legend}`}</VisuallyHidden>
            </>
          }
          hint={searchHelpText}
          width={20}
          onChange={event => setSearchTerm(event.target.value)}
          onKeyPress={event => {
            if (event.key === 'Enter') {
              event.preventDefault();
            }
          }}
        />

        <div className={styles.optionsContainer}>
          <span
            aria-live="polite"
            aria-atomic
            className="govuk-visually-hidden"
          >
            {`${visibleOptions.length} option${
              visibleOptions.length === 1 ? '' : 's'
            } found`}
          </span>

          {visibleOptions.length === 0 && <p>No options available.</p>}

          {visibleOptions.length > 1 && (
            <ButtonText
              id={`${id}-all`}
              className={styles.selectAll}
              underline={false}
              onClick={() =>
                updateValues(
                  parentName,
                  isAllChecked
                    ? without(selectedParents, ...visibleParentValues)
                    : uniq([...selectedParents, ...visibleParentValues]),
                )
              }
            >
              {getDefaultSelectAllText(
                isAllChecked,
                visibleParentValues.length,
              )}
              <VisuallyHidden>{` for ${legend}`}</VisuallyHidden>
            </ButtonText>
          )}

          <div className="govuk-checkboxes govuk-checkboxes--small">
            {visibleOptions.map(({ option, matchingChildren }) => {
              const children = option.options ?? [];
              const isExpanded = expanded.includes(option.value);

              // When searching, show the matching children
              // until all the children are shown.
              const shownChildren = isExpanded
                ? children
                : (matchingChildren ?? []);

              return (
                <div key={option.value}>
                  <FormCheckbox
                    id={`${id}-${option.value}`}
                    name={parentName}
                    label={option.label}
                    hint={option.hint}
                    value={option.value}
                    disabled={disabled}
                    checked={selectedParents.includes(option.value)}
                    onChange={() =>
                      toggleValue(parentName, selectedParents, option.value)
                    }
                  />

                  {children.length > 0 && (
                    <>
                      {shownChildren.length > 0 &&
                        renderChildren(option, shownChildren)}

                      <ButtonText
                        className={styles.toggleChildren}
                        ariaControls={`${id}-${option.value}-children`}
                        ariaExpanded={isExpanded}
                        onClick={() => toggleExpanded(option.value)}
                      >
                        {getToggleText({
                          childLabelPlural,
                          isExpanded,
                          isPartial: shownChildren.length > 0 && !isExpanded,
                          total: children.length,
                        })}
                        <VisuallyHidden>{` for ${option.label}`}</VisuallyHidden>
                      </ButtonText>
                    </>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      </FormFieldset>
    </FilterAccordion>
  );

  function getToggleText({
    childLabelPlural: plural,
    isExpanded,
    isPartial,
    total,
  }: {
    childLabelPlural: string;
    isExpanded: boolean;
    isPartial: boolean;
    total: number;
  }) {
    const lowerPlural = plural.toLowerCase();
    const label = total === 1 ? childLabel.toLowerCase() : lowerPlural;

    if (isExpanded) {
      return `Hide ${label}`;
    }

    return isPartial ? `Show all ${lowerPlural} (${total})` : `Show ${label}`;
  }
}
