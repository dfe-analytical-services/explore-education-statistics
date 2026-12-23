# Branding

The service can run under more than one brand, such as explore education statistics (EES) and
explore government statistics (EGS). Each deployed environment shows one brand. A brand sets the
service name, the organisation that runs it, contact details, related services, and some optional
sections such as statistical policy enquiries.

In the code, a brand is called a **tenant**.

## Where things live

| What                                                                        | Where                                                                    |
| --------------------------------------------------------------------------- | ------------------------------------------------------------------------ |
| The `Tenant` type and the `TenantKey` union                                 | `types.ts`                                                               |
| One file per brand, e.g. `eesTenant.ts`, `egsTenant.ts`                     | this folder                                                              |
| The `tenants` lookup, `defaultTenantKey`, `isTenantKey()` and `getTenant()` | `index.ts`                                                               |
| `TenantContextProvider` and `useTenant()`                                   | `src/explore-education-statistics-common/src/contexts/TenantContext.tsx` |
| Test brands: `testTenant`, `minimalTestTenant` and `fullTestTenant`         | `src/explore-education-statistics-common/test/testTenant.ts`             |

EES is the default brand.

## Using the brand in code

- **In React components**, use `useTenant()`. It throws if there's no `TenantContextProvider`
  above it. The context has no default value, so every app must wrap itself in a
  `TenantContextProvider`.
- **In the public frontend outside React**, e.g. metadata builders, use `getCurrentTenant()` from
  `src/explore-education-statistics-frontend/src/utils/getCurrentTenant.ts`.
- **Admin** always uses the EES brand for now. Its `App.tsx` passes `eesTenant` to the provider.

Never hard-code brand text such as the service name, the organisation's name or contact
details. Read them from the tenant instead.

### The brand text lint rule

The `local/no-tenant-specific-text` ESLint rule reports "education" (any case), "DfE" and "EES"
in the public frontend's and common's `.tsx` files. Tests and prototypes aren't checked. The rule is
in `eslint-rules/no-tenant-specific-text.mjs` and is turned on in the root `eslint.config.mjs`. Its
tests run with `pnpm test:eslint-rules`.

It checks JSX text, JSX attribute values, strings and template literals. It skips:

- the `className`, `id`, `href`, `src`, `testId`, `to` and `data-*` attributes, including strings
  inside them, such as `className={classNames('…')}`;
- import and export paths;
- object property keys;
- strings that start with `/`, such as URL paths.

A hit is an error, so it fails `pnpm lint`, CI and the pre-commit hook. Fix it by reading the text
from the brand. If the text genuinely isn't brand text, or needs content that doesn't exist yet,
disable the rule for that line with a reason:

```tsx
// eslint-disable-next-line local/no-tenant-specific-text -- Skills England's address, not brand text.
const skillsEnglandEmail = 'skills.england@education.gov.uk';
```

In JSX, use `{/* eslint-disable-next-line local/no-tenant-specific-text -- <reason> */}` on the
line before the element. When the reported text starts partway through an element, wrap the
element in `{/* eslint-disable local/no-tenant-specific-text -- <reason> */}` and
`{/* eslint-enable local/no-tenant-specific-text */}`.

Some text is specific to EES but can't be fixed by reading a brand field, because another brand
needs different wording, not a word swap. Until that content exists, disable the rule with a reason
starting `TODO EGS white-labelling:`. Searching for that prefix then lists every place that still
needs content for EGS.

### Choosing the right field

| Field                                       | Use it for                                                                                 | EES example                                             |
| ------------------------------------------- | ------------------------------------------------------------------------------------------ | ------------------------------------------------------- |
| `service.nameStartSentence`                 | Standalone, at the start of a sentence or heading, or after a hyphen                       | "Explore education statistics"                          |
| `service.nameMidSentence`                   | Mid-sentence                                                                               | "contact the explore education statistics team"         |
| `service.subjectStartSentence`              | The subject the statistics cover, at the start of a sentence, heading or link text         | "Education" in "Education statistics: glossary"         |
| `service.subjectMidSentence`                | The subject the statistics cover, mid-sentence                                             | "education" in "a repository for education statistics"  |
| `organisation.name`                         | Labels, modifiers and metadata                                                             | "official Department for Education statistics"          |
| `organisation.nameWithArticleStartSentence` | Running text, at the start of a sentence. Includes "The" where the organisation takes one. | "The Department for Education is…"                      |
| `organisation.nameWithArticleMidSentence`   | Running text, mid-sentence. Includes "the" where the organisation takes one.               | "operated by the Department for Education"              |
| `organisation.acronym`                      | Optional. Show it only when present, e.g. as " (DfE)".                                     | "DfE"                                                   |
| `statisticsOverviewPageTitle`               | The name of the statistics overview pages, in Admin's labels for managing them             | "Education in Numbers" in "Manage Education in Numbers" |

Text that appears at the start of a sentence and mid-sentence comes as a pair of fields, so
templates never need to change a brand's capitalisation.

Service names leave out the word "service", so add it where needed, e.g. "The {name} service is
operated by...".

For a possessive, add `'s` to the field that fits, e.g.
`` `${organisation.acronym || organisation.nameWithArticleMidSentence}'s` `` gives "DfE's", or "the
Test Organisation's" for a brand with no acronym. Use `||` rather than `??`, so a blank acronym
falls back to the name.

### Optional sections

These fields are optional. When a brand leaves one out, hide the section that uses it rather than
showing placeholder text:

- `relatedServices`
- `userResearchBanner`
- `organisation.publicEnquiries`
- `pressOffice`
- `headOfProfession`
- `freedomOfInformationUrl`
- `officialStatisticsStandardsUrl`

## Brands are public

Every brand is bundled into the public site and sent to the browser. Only add fields that are safe
to publish. Any Admin-only brand settings must go in the Admin project, not in the common `Tenant`
type.

A test in `__tests__/index.test.ts` checks that every brand only has fields from an agreed public
list, to avoid branding details from other brandable sources leaking into browsers e.g. strings
specifically from Admin.

## Adding a brand

1. Add the brand's key to `TenantKey` in `types.ts`.
2. Add `<key>Tenant.ts` to this folder, typed with `as const satisfies Tenant`, so that a missing
   or unknown field fails type-checking.
3. Register it in `tenants` in `index.ts`.
4. Add the key to the `@allowed` list of the `tenant` parameter in each app's app settings Bicep
   file under `infrastructure/templates/main-app-release/appsettings/`. At the moment only the
   public site has one: `public-site/public-site-appsettings.bicep`.

The existing tests in `__tests__/index.test.ts` cover every brand in `tenants` automatically.

## Adding a field

1. Add it to `Tenant` or one of its nested types in `types.ts`. If the section it supports can be hidden, make it optional.
2. Add a value to every brand's `.ts` file.
3. If it's a new top-level field for the public site, add it to `publicTenantFields` in
   `__tests__/index.test.ts`. That list is the record of what's allowed to be public.
4. Add it to the test brands in `testTenant.ts`. `fullTestTenant` should always include every optional field.

## Testing with a brand

The common `render()` helper in `@common-test/render` wraps components in a
`TenantContextProvider`. It uses EES unless you pass a different brand:

```tsx
render(<ContactPage />, { tenant: testTenant });
```

Test with a non-EES brand when text comes from the brand, so the test fails if the text is
hard-coded:

- `testTenant` leaves out all the optional top-level sections.
- `minimalTestTenant` also leaves out the organisation's acronym and public enquiries.
- `fullTestTenant` has every optional section.

## Choosing an environment's brand

### Locally

The public frontend reads the brand key from the `TENANT` environment variable, which is `ees` in
`src/explore-education-statistics-frontend/.env`. To run as another brand, set it in `.env.local`
and restart the frontend:

```
TENANT=egs
```

### Deployed environments

To change an environment's brand, set `tenant` in its "Common - <env>" variable group, then run
both pipelines below.

### Main application release pipeline

1. The main application release pipeline reads a `tenant` variable for each environment. The
   environment's "Common - <env>" variable group holds it. If it doesn't, the default of `ees`
   in `infrastructure/templates/main-app-release/ci/stages/deploy.yml` applies.
2. The public site's deploy job passes it to the `tenant` parameter of
   `public-site-appsettings.bicep`.
3. The Bicep sets it as the public site's `TENANT` app setting.

### Public API pipeline

1. The Public API pipeline reads the same `tenant` variable from the environment's
   "Common - <env>" variable group. If it doesn't, the default of `ees` in
   `infrastructure/templates/public-api/ci/stages/deploy.yml` applies.
2. Its Bicep deploy task passes it to the `tenant` parameter of `public-api/main.bicep`.
3. The Bicep sets it as the Public API Container App's `Tenant__Key` setting, which filters its
   publication list.

### Unknown brand keys

- **In a deployment**, a key that isn't in the Bicep `@allowed` list fails the deploy at template
  validation, before any app settings change. A blank `tenant` in a variable group fails the same
  way.
- **If `TENANT` is set some other way**, e.g. edited by hand in the app settings or mistyped in
  `.env.local`, the public site still starts and shows the EES brand.
  `src/explore-education-statistics-frontend/src/instrumentation.ts` logs an error once at startup,
  which reaches App Insights as an exception.

## Search

Release and data set search documents have a `tenant` field, taken from the tenant of their
publication's theme. The public site's search routes and the Public API's publication list only
return documents for their environment's brand. For EES, they also return documents with no
`tenant`, which covers everything indexed before the field was added.

### Reindexing an environment

Reindex an environment the first time the `tenant` field is deployed to it, so that every document
has a `tenant`, and again whenever a theme's tenant changes in its database.

1. Run the search pipeline (`infrastructure/templates/search/ci`) with "Create/update the Azure AI
   Search configuration after deployment?" set to "Yes". This adds the `tenant` field to the
   indexes and deploys the search docs function app.
   - Azure AI Search will reject a filter on a field that isn't in the index definition, so do
     this before deploying any app that filters on `tenant`, or search breaks.
   - Once the field is in the index, search keeps working before the reindex. Existing documents
     have a null `tenant`, which the EES filter's `tenant eq null` matches.
2. Run the main application release pipeline, so that the Content API includes `tenant` in the
   documents it builds.
3. From an IP address in the environment's maintenance IP ranges, which the search docs function
   app's firewall allows, `POST` to each of its full reset functions:

   ```
   POST https://<search docs function app>/api/FullReleaseDocumentsReset
   POST https://<search docs function app>/api/FullDataSetDocumentsReset
   ```

   Each removes its documents, queues a refresh for each publication, and runs its indexer as the
   refreshes complete. The response gives the number of documents removed and publications queued.

## Production always uses EES

Production must only ever show the EES brand. The app settings Bicep enforces this by using `ees` in
Production, ignoring whatever `tenant` is set to:

```bicep
var validatedTenant = environmentName == 'Production' ? 'ees' : tenant
```
