/**
 * The brand (tenant) keys the public site accepts, for code that can't import
 * the TypeScript `tenants` lookup, such as `server.js`.
 *
 * Must match the keys of `tenants` in
 * `@common/tenants/index.ts`. A Jest test checks this.
 */
module.exports = ['ees'];
