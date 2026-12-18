import ErrorSummary, {
  ErrorSummaryMessage,
} from '@common/components/ErrorSummary';
import { FormIdContextProvider } from '@common/components/form/contexts/FormIdContext';
import createErrorHelper from '@common/components/form/validation/createErrorHelper';
import useMountedRef from '@common/hooks/useMountedRef';
import useToggle from '@common/hooks/useToggle';
import { isEqual } from 'lodash';
import camelCase from 'lodash/camelCase';
import has from 'lodash/has';
import React, {
  FormEvent,
  ReactNode,
  useCallback,
  useEffect,
  useMemo,
  useRef,
} from 'react';
import { ValidationProblemError } from '@common/services/types/problemDetails';
import {
  isServerValidationError,
  mapServerFieldErrors,
} from '@common/validation/serverValidations';
import { FieldValues, Path, useFormContext, useWatch } from 'react-hook-form';
import { AxiosError } from 'axios';

interface Props<TFormValues extends FieldValues> {
  children: ReactNode;
  id: string;
  initialTouched?: Path<TFormValues>[];
  noValidate?: boolean;
  submitId?: string;
  showErrorSummary?: boolean;
  visuallyHiddenErrorSummary?: boolean;
  parseAxiosErrors?: boolean;
  onChange?: (values: Partial<TFormValues>) => Promise<void> | void;
  onSubmit: (values: TFormValues) => Promise<void> | void;
}

/**
 * Prefix a validation error's message with its path (if it has one), so
 * the user can tell which part of the request it relates to.
 */
function formatValidationError({ path, message }: ValidationProblemError) {
  return path ? `${path}: ${message}` : message;
}

/**
 * Form wrapper to integrate with React Hook Form.
 *
 * This provides a bunch of conveniences for displaying errors
 * and linking to them correctly (in error message hrefs) as
 * long as certain conventions are followed.
 *
 * Fields with errors should have ids which share the form's
 * id and camelCased value key in the form
 * e.g. if form id is `timePeriodForm`, then a form value with a
 * key of `startDate` should have a field with an id of
 * `timePeriodForm-startDate`.
 *
 * Additional errors upon submitting the form e.g. from server
 * requests will also be added to the error summary. These
 * will link to the `submitId` prop.
 */
export default function Form<TFormValues extends FieldValues>({
  children,
  id,
  initialTouched,
  noValidate = true,
  submitId = `${id}-submit`,
  showErrorSummary = true,
  visuallyHiddenErrorSummary = false,
  parseAxiosErrors = false,
  onChange,
  onSubmit,
}: Props<TFormValues>) {
  const isMounted = useMountedRef();

  const {
    formState: {
      errors,
      submitCount,
      touchedFields,
      isSubmitted,
      isSubmitting,
    },
    handleSubmit: submit,
    setError,
  } = useFormContext<TFormValues>();

  const values = useWatch<TFormValues>();
  const previousValues = useRef(values);
  const previousSubmitCount = useRef(submitCount);

  useEffect(() => {
    if (!isEqual(previousValues.current, values)) {
      onChange?.(values);
    }
  }, [previousValues, values, onChange]);

  const { getAllErrors } = createErrorHelper({
    errors,
    initialTouched,
    isSubmitted,
    touchedFields,
  });
  const [hasSummaryFocus, toggleSummaryFocus] = useToggle(false);

  const allErrors = useMemo<ErrorSummaryMessage[]>(() => {
    return Object.entries(getAllErrors()).map(([field, message]) => {
      return {
        id:
          field !== 'root' && !field.startsWith('root.')
            ? `${id}-${field
                .split('.') // nested fields in react hook form use the format `field.NestedField`
                .map(fieldPart => camelCase(fieldPart))
                .join('-')}`
            : submitId,
        message: typeof message === 'string' ? message : '',
      };
    });
  }, [getAllErrors, id, submitId]);

  useEffect(() => {
    if (!isMounted.current) {
      return;
    }

    previousValues.current = values;
  }, [isSubmitted, submitCount, values, isMounted]);

  useEffect(() => {
    if (!isMounted.current) {
      return;
    }

    if (allErrors.length && submitCount !== previousSubmitCount.current) {
      toggleSummaryFocus.on();
      previousSubmitCount.current = submitCount;
    }
  }, [allErrors, isMounted, submitCount, toggleSummaryFocus]);

  const handleSubmit = useCallback(
    async (event: FormEvent) => {
      event.preventDefault();

      if (isSubmitting) {
        return;
      }

      toggleSummaryFocus.off();

      await submit(async data => {
        try {
          await onSubmit(data);
        } catch (e) {
          if (!parseAxiosErrors) throw e;

          // Validation problem responses (e.g. passed through from the
          // Public API) have error paths that don't correspond to form
          // fields, so show each error in the summary with its path.
          if (isServerValidationError(e)) {
            const validationProblem = e.response?.data;
            // Errors with blank messages (e.g. code-only errors) can't be
            // displayed, so leave them to the fallback error handling.
            const validationErrors = (validationProblem?.errors ?? []).filter(
              error => error.message?.trim(),
            );

            if (!validationProblem || !validationErrors.length) throw e;

            // Let FormProvider show errors that map to form fields inline.
            const hasFieldErrors = mapServerFieldErrors(validationProblem).some(
              ({ field }) => has(data, field),
            );

            if (hasFieldErrors) throw e;

            validationErrors.forEach((error, index) => {
              setError(`root.axios${index}`, {
                message: formatValidationError(error),
              });
            });
            return;
          }

          if (!(e instanceof AxiosError)) throw e;

          const status = e.response?.status ?? 0;
          const contentType = String(
            e.response?.headers?.['content-type'] ?? '',
          );

          // Only handle client errors with plain text bodies, so we don't
          // surface e.g. HTML error pages from a gateway.
          if (status < 400 || status >= 500) throw e;
          if (contentType && !contentType.startsWith('text/plain')) throw e;

          const errorMessage = e.response?.data;

          if (typeof errorMessage !== 'string') throw e;

          // C# might return a stack trace error, so strip out the trace, and just use the first line
          let firstLine = errorMessage.trim().split(/\r?\n/)[0].trim();

          // parse a C# exception to just the message
          const exceptionRegexp = /^(?:[A-Za-z_]\w*\.)+\w*Exception:\s*(.+)$/;
          const matched = firstLine.match(exceptionRegexp);
          if (matched) firstLine = matched[1].trim();

          // Fall back to the default error handling if there's no message
          if (!firstLine) throw e;

          setError('root.axios', { message: firstLine });
        }
      })(event);
    },
    [
      isSubmitting,
      toggleSummaryFocus,
      submit,
      onSubmit,
      parseAxiosErrors,
      setError,
    ],
  );

  return (
    <FormIdContextProvider id={id}>
      <form id={id} noValidate={noValidate} onSubmit={handleSubmit}>
        {showErrorSummary && (
          <ErrorSummary
            errors={allErrors}
            focusOnError={hasSummaryFocus && !visuallyHiddenErrorSummary}
            visuallyHidden={visuallyHiddenErrorSummary}
            onFocus={toggleSummaryFocus.off}
          />
        )}

        {children}
      </form>
    </FormIdContextProvider>
  );
}
