// The test cases are source code, so they contain template literal syntax in strings.
/* eslint-disable no-template-curly-in-string */
import { describe, it } from 'node:test';
import tsParser from '@typescript-eslint/parser';
import { RuleTester } from 'eslint';
import rule from '../no-tenant-specific-text.mjs';

RuleTester.describe = describe;
RuleTester.it = it;

const ruleTester = new RuleTester({
  languageOptions: {
    parser: tsParser,
    parserOptions: {
      ecmaFeatures: { jsx: true },
    },
  },
});

const error = { messageId: 'tenantSpecificText' };

ruleTester.run('no-tenant-specific-text', rule, {
  valid: [
    // Text with no brand-specific words.
    '<p>Explore statistics</p>',
    "const title = 'Explore statistics';",
    // Words that only contain a brand-specific word.
    '<p>Educational content</p>',
    "const name = 'FEES_TABLE';",
    // DfE and EES are case-sensitive.
    "const word = 'dfe ees';",
    // Ignored JSX attributes.
    '<div className="education-banner" />',
    '<div id="education" />',
    '<a href="https://www.gov.uk/government/organisations/department-for-education" />',
    '<img src="education.png" />',
    '<Panel testId="education" />',
    '<Link to="education-in-numbers" />',
    '<div data-testid="education" />',
    "<div className={classNames('education-banner', 'other')} />",
    '<div className={`education-${size}`} />',
    // Import and export sources.
    "import EducationPage from '@frontend/modules/education/EducationPage';",
    "export { default } from '@frontend/modules/education/EducationPage';",
    "export * from '@frontend/modules/education';",
    "const page = import('@frontend/modules/education/EducationPage');",
    // Object property keys.
    "const counts = { 'education': 1 };",
    // Strings starting with a slash, such as URL paths.
    "const url = '/education-in-numbers';",
    'const url = `/education-in-numbers/${slug}`;',
    'const url = `${baseUrl}/education-in-numbers`;',
  ],
  invalid: [
    // JSX text.
    { code: '<p>Explore education statistics</p>', errors: [error] },
    { code: '<p>Published by the DfE</p>', errors: [error] },
    { code: '<p>Find out about EES</p>', errors: [error] },
    { code: '<p>EDUCATION</p>', errors: [error] },
    // JSX attribute string values.
    { code: '<Page title="Education statistics" />', errors: [error] },
    { code: "<Page title={'Education statistics'} />", errors: [error] },
    { code: '<Page title={`Education ${name}`} />', errors: [error] },
    // String literals.
    { code: "const title = 'Explore education statistics';", errors: [error] },
    {
      code: "const items = [{ name: 'Education in Numbers' }];",
      errors: [error],
    },
    // Template literal quasis: each matching quasi is reported.
    {
      code: 'const text = `DfE publishes ${count} education releases`;',
      errors: [error, error],
    },
    // Object property values are still checked.
    { code: "const counts = { education: 'education' };", errors: [error] },
  ],
});
