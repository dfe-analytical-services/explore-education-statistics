import ButtonText from '@common/components/ButtonText';
import Tag from '@common/components/Tag';
import VisuallyHidden from '@common/components/VisuallyHidden';
import FormCheckbox from '@common/components/form/FormCheckbox';
import FormFieldset from '@common/components/form/FormFieldset';
import FormTextSearchInput from '@common/components/form/FormTextSearchInput';
import styles from '@common/components/form/FormFieldCheckboxParentChildMenu.module.scss';
import { getDefaultSelectAllText } from '@common/components/form/FormCheckboxGroup';
import FilterAccordion from '@common/modules/table-tool/components/FilterAccordion';
import { Dictionary } from '@common/types/util';
import naturalOrderBy from '@common/utils/array/naturalOrderBy';
import get from 'lodash/get';
import without from 'lodash/without';
import omitBy from 'lodash/omitBy';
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
    getValues,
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
  // How each parent's children are shown. By default, children are hidden
  // unless they match the search term, or one of them is initially selected
  // (e.g. when editing the step or arriving from a search result).
  const [childrenShown, setChildrenShown] = useState<
    Dictionary<'all' | 'none'>
  >(() => {
    const initialChildren: string[] = getValues(childName) ?? [];

    return options.reduce<Dictionary<'all' | 'none'>>((acc, option) => {
      if (
        option.options?.some(child => initialChildren.includes(child.value))
      ) {
        acc[option.value] = 'all';
      }
      return acc;
    }, {});
  });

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

  const setParentChildrenShown = (value: string, shown: 'all' | 'none') => {
    setChildrenShown(current => ({ ...current, [value]: shown }));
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
          onChange={event => {
            setSearchTerm(event.target.value);
            // Show the matches for a new search even if
            // the children were hidden for the last one.
            setChildrenShown(current => omitBy(current, v => v === 'none'));
          }}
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
              const childrenId = `${id}-${option.value}-children`;

              let shownChildren: ChildCheckboxOption[];

              switch (childrenShown[option.value]) {
                case 'all':
                  shownChildren = children;
                  break;
                case 'none':
                  shownChildren = [];
                  break;
                default:
                  // When searching, show the matching children.
                  shownChildren = matchingChildren ?? [];
              }

              const isShowingChildren = shownChildren.length > 0;
              const isShowingSomeChildren =
                isShowingChildren && shownChildren.length < children.length;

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
                      {isShowingChildren &&
                        renderChildren(option, shownChildren)}

                      <div className={styles.toggleChildren}>
                        {isShowingSomeChildren && (
                          <ButtonText
                            ariaControls={childrenId}
                            className="govuk-!-margin-right-3"
                            onClick={() =>
                              setParentChildrenShown(option.value, 'all')
                            }
                          >
                            {`Show all ${childLabelPlural.toLowerCase()} (${
                              children.length
                            })`}
                            <VisuallyHidden>
                              {` for ${option.label}`}
                            </VisuallyHidden>
                          </ButtonText>
                        )}

                        <ButtonText
                          ariaControls={childrenId}
                          ariaExpanded={isShowingChildren}
                          onClick={() =>
                            setParentChildrenShown(
                              option.value,
                              isShowingChildren ? 'none' : 'all',
                            )
                          }
                        >
                          {`${isShowingChildren ? 'Hide' : 'Show'} ${
                            children.length === 1
                              ? childLabel.toLowerCase()
                              : childLabelPlural.toLowerCase()
                          }`}
                          <VisuallyHidden>{` for ${option.label}`}</VisuallyHidden>
                        </ButtonText>
                      </div>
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
}
