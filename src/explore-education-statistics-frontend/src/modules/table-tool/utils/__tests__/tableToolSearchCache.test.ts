import logger from '@common/services/logger';
import { testFinalResult } from '@frontend/modules/table-tool/components/__tests__/__data__/tableData';
import tableToolSearchCache, {
  cacheKey,
  CachedSearch,
  CachedSearchIdentity,
  maxCachedSearches,
} from '@frontend/modules/table-tool/utils/tableToolSearchCache';

jest.mock('@common/services/logger');

describe('tableToolSearchCache', () => {
  const identity: CachedSearchIdentity = {
    publicationId: 'publication-1',
    releaseVersionId: 'release-version-1',
  };

  const resultsSearch: CachedSearch = {
    query: 'test query',
    outcome: { kind: 'results', datasets: [testFinalResult] },
  };

  const noResultsSearch: CachedSearch = {
    query: 'no results query',
    outcome: { kind: 'noResults' },
  };

  const getStoredEntries = () =>
    JSON.parse(window.sessionStorage.getItem(cacheKey) ?? 'null');

  const setStoredEntries = (entries: unknown[]) =>
    window.sessionStorage.setItem(cacheKey, JSON.stringify(entries));

  beforeEach(() => {
    window.sessionStorage.clear();
    jest.mocked(logger.error).mockClear();
  });

  afterEach(() => {
    jest.restoreAllMocks();
  });

  describe('save', () => {
    test('saves the search and returns its ID', () => {
      const id = tableToolSearchCache.save(identity, resultsSearch);

      expect(id).toEqual(expect.any(String));
      expect(getStoredEntries()).toEqual([
        {
          id,
          publicationId: 'publication-1',
          releaseVersionId: 'release-version-1',
          query: 'test query',
          outcome: { kind: 'results', datasets: [testFinalResult] },
        },
      ]);
    });

    test('adds each search to the end, with a different ID', () => {
      const id1 = tableToolSearchCache.save(identity, resultsSearch);
      const id2 = tableToolSearchCache.save(identity, noResultsSearch);

      expect(id1).not.toEqual(id2);
      expect(
        getStoredEntries().map((entry: { id: string }) => entry.id),
      ).toEqual([id1, id2]);
    });

    test('removes the oldest search when saving to a full cache', () => {
      const ids = Array.from({ length: maxCachedSearches }, (_, i) =>
        tableToolSearchCache.save(identity, {
          ...noResultsSearch,
          query: `query ${i + 1}`,
        }),
      );

      const newId = tableToolSearchCache.save(identity, resultsSearch);

      expect(
        getStoredEntries().map((entry: { id: string }) => entry.id),
      ).toEqual([...ids.slice(1), newId]);
      expect(tableToolSearchCache.get(ids[0]!, identity)).toBeUndefined();
      expect(tableToolSearchCache.get(newId!, identity)).toEqual(resultsSearch);
    });

    test.each([
      ['unparseable', '{nope'],
      ['not an array', JSON.stringify({ entries: [{}] })],
    ])('replaces stored data that is %s', (_, value) => {
      window.sessionStorage.setItem(cacheKey, value);

      const id = tableToolSearchCache.save(identity, resultsSearch);

      expect(getStoredEntries()).toHaveLength(1);
      expect(tableToolSearchCache.get(id!, identity)).toEqual(resultsSearch);
    });

    test('does not change unrelated session storage entries', () => {
      window.sessionStorage.setItem('unrelated', 'value');

      for (let i = 0; i < maxCachedSearches + 5; i += 1) {
        tableToolSearchCache.save(identity, resultsSearch);
      }

      expect(getStoredEntries()).toHaveLength(maxCachedSearches);
      expect(window.sessionStorage.getItem('unrelated')).toBe('value');
    });

    test('returns undefined and logs a sanitised error when the write fails', () => {
      jest.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
        throw new DOMException('Quota exceeded', 'QuotaExceededError');
      });

      expect(
        tableToolSearchCache.save(identity, resultsSearch),
      ).toBeUndefined();

      expect(logger.error).toHaveBeenCalledTimes(1);

      const loggedError = jest.mocked(logger.error).mock.calls[0][0] as Error;
      expect(loggedError.message).toBe(
        'Could not cache table tool search (QuotaExceededError)',
      );
      expect(loggedError.message).not.toContain('test query');
    });

    test('keeps existing searches when the write fails', () => {
      const id = tableToolSearchCache.save(identity, noResultsSearch);

      jest.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
        throw new DOMException('Quota exceeded', 'QuotaExceededError');
      });

      tableToolSearchCache.save(identity, resultsSearch);

      expect(tableToolSearchCache.get(id!, identity)).toEqual(noResultsSearch);
    });

    test('returns undefined when session storage is inaccessible', () => {
      jest.spyOn(window, 'sessionStorage', 'get').mockImplementation(() => {
        throw new DOMException('Blocked', 'SecurityError');
      });

      expect(
        tableToolSearchCache.save(identity, resultsSearch),
      ).toBeUndefined();
      expect(logger.error).toHaveBeenCalledTimes(1);
    });

    test('returns undefined when an ID cannot be generated', () => {
      jest.spyOn(crypto, 'randomUUID').mockImplementation(() => {
        throw new TypeError('Not a secure context');
      });

      expect(
        tableToolSearchCache.save(identity, resultsSearch),
      ).toBeUndefined();
      expect(getStoredEntries()).toBeNull();
    });
  });

  describe('get', () => {
    test('returns a saved search with results', () => {
      const id = tableToolSearchCache.save(identity, resultsSearch);

      expect(tableToolSearchCache.get(id!, identity)).toEqual(resultsSearch);
    });

    test('returns a saved search with no results', () => {
      const id = tableToolSearchCache.save(identity, noResultsSearch);

      expect(tableToolSearchCache.get(id!, identity)).toEqual(noResultsSearch);
    });

    test('returns the search matching each ID', () => {
      const id1 = tableToolSearchCache.save(identity, resultsSearch);
      const id2 = tableToolSearchCache.save(identity, noResultsSearch);

      expect(tableToolSearchCache.get(id1!, identity)).toEqual(resultsSearch);
      expect(tableToolSearchCache.get(id2!, identity)).toEqual(noResultsSearch);
    });

    test('returns undefined when nothing is stored', () => {
      expect(tableToolSearchCache.get('missing', identity)).toBeUndefined();
    });

    test('returns undefined for a missing ID', () => {
      tableToolSearchCache.save(identity, resultsSearch);

      expect(tableToolSearchCache.get('missing', identity)).toBeUndefined();
    });

    test('returns undefined for a different publication', () => {
      const id = tableToolSearchCache.save(identity, resultsSearch);

      expect(
        tableToolSearchCache.get(id!, {
          ...identity,
          publicationId: 'publication-2',
        }),
      ).toBeUndefined();
    });

    test('returns undefined for a different release version', () => {
      const id = tableToolSearchCache.save(identity, resultsSearch);

      expect(
        tableToolSearchCache.get(id!, {
          ...identity,
          releaseVersionId: 'release-version-2',
        }),
      ).toBeUndefined();
    });

    test.each([
      ['unparseable', '{nope'],
      [
        'not an array',
        JSON.stringify({
          entries: [{ id: 'id', ...identity, ...resultsSearch }],
        }),
      ],
    ])('returns undefined when the stored data is %s', (_, value) => {
      window.sessionStorage.setItem(cacheKey, value);

      expect(tableToolSearchCache.get('id', identity)).toBeUndefined();
    });

    test.each([
      ['an empty query', { query: '' }],
      ['a missing outcome', { outcome: undefined }],
      ['an unknown outcome kind', { outcome: { kind: 'other' } }],
      [
        'results without a data sets array',
        { outcome: { kind: 'results', datasets: 'nope' } },
      ],
    ])('returns undefined for an entry with %s', (_, overrides) => {
      setStoredEntries([
        null,
        'not an object',
        { id: 'id', ...identity, ...resultsSearch, ...overrides },
      ]);

      expect(tableToolSearchCache.get('id', identity)).toBeUndefined();
    });

    test('ignores invalid entries alongside the requested one', () => {
      setStoredEntries([
        null,
        'not an object',
        { id: 'id', ...identity, ...resultsSearch },
      ]);

      expect(tableToolSearchCache.get('id', identity)).toEqual(resultsSearch);
    });

    test('returns undefined when session storage is inaccessible', () => {
      jest.spyOn(window, 'sessionStorage', 'get').mockImplementation(() => {
        throw new DOMException('Blocked', 'SecurityError');
      });

      expect(tableToolSearchCache.get('id', identity)).toBeUndefined();
    });
  });
});
