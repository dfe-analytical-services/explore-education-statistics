import logger from '@common/services/logger';
import { FinalDataset } from '@frontend/services/tableToolSearchService';

/**
 * Caches completed natural-language table tool searches in
 * session storage, so they can be restored (without rerunning the
 * search) when the user navigates back to, or refreshes, the page.
 *
 * Searches are stored oldest first in a single array, each with a
 * random ID that the page adds to its URL.
 */

export type SearchOutcome =
  { kind: 'results'; datasets: FinalDataset[] } | { kind: 'noResults' };

export interface CachedSearch {
  query: string;
  outcome: SearchOutcome;
}

export interface CachedSearchIdentity {
  publicationId: string;
  releaseVersionId: string;
}

interface CacheEntry extends CachedSearch, CachedSearchIdentity {
  id: string;
}

export const cacheKey = 'ees_tableToolSearches';
export const maxCachedSearches = 10;

/**
 * @returns the stored entries, or an empty array if there's no
 * stored data, or it can't be parsed, or it isn't an array.
 * Entries are only validated when they're read back by `get`.
 */
function readEntries(storage: Storage): unknown[] {
  const value = storage.getItem(cacheKey);

  if (!value) {
    return [];
  }

  try {
    const entries: unknown = JSON.parse(value);

    return Array.isArray(entries) ? entries : [];
  } catch {
    return [];
  }
}

function isValidOutcome(outcome: unknown): outcome is SearchOutcome {
  if (!outcome || typeof outcome !== 'object' || !('kind' in outcome)) {
    return false;
  }

  if (outcome.kind === 'noResults') {
    return true;
  }

  return (
    outcome.kind === 'results' &&
    'datasets' in outcome &&
    Array.isArray(outcome.datasets)
  );
}

function isValidEntry(
  entry: Partial<CacheEntry> | undefined,
  identity: CachedSearchIdentity,
): entry is CacheEntry {
  return (
    !!entry &&
    entry.publicationId === identity.publicationId &&
    entry.releaseVersionId === identity.releaseVersionId &&
    typeof entry.query === 'string' &&
    entry.query.length > 0 &&
    isValidOutcome(entry.outcome)
  );
}

const tableToolSearchCache = {
  /**
   * Save a completed search, removing the oldest
   * if there are more than {@link maxCachedSearches}.
   *
   * @returns the new entry's ID, or `undefined` if it couldn't be saved.
   */
  save(
    identity: CachedSearchIdentity,
    search: CachedSearch,
  ): string | undefined {
    try {
      const storage = window.sessionStorage;
      const id = crypto.randomUUID();

      const entry: CacheEntry = {
        id,
        publicationId: identity.publicationId,
        releaseVersionId: identity.releaseVersionId,
        query: search.query,
        outcome: search.outcome,
      };

      const entries = [...readEntries(storage), entry].slice(
        -maxCachedSearches,
      );

      storage.setItem(cacheKey, JSON.stringify(entries));

      return id;
    } catch (err) {
      const name = err instanceof Error ? err.name : 'Unknown error';
      logger.error(new Error(`Could not cache table tool search (${name})`));

      return undefined;
    }
  },

  /**
   * Get a saved search, if it exists and was saved
   * for the given publication and release version.
   */
  get(id: string, identity: CachedSearchIdentity): CachedSearch | undefined {
    try {
      const entries = readEntries(
        window.sessionStorage,
      ) as (Partial<CacheEntry> | null)[];
      const entry =
        entries.find(candidate => candidate?.id === id) ?? undefined;

      if (!isValidEntry(entry, identity)) {
        return undefined;
      }

      return {
        query: entry.query,
        outcome: entry.outcome,
      };
    } catch {
      return undefined;
    }
  },
};

export default tableToolSearchCache;
