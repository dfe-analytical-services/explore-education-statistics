# Searchable Docs Function App

This is an Azure Function App project, which maintains the searchable documents that Azure AI Search indexes to provide
the search on the public site.

There are two types of search documents:

- **Release documents** - one per publication, for its latest published release. Used by the 'Statistical releases' tab
  of the search page.
- **Data set documents** - one per data file in the latest published version of each release. Used by the 'Data sets' tab
  of the search page.

Each document is stored as a blob in the Search storage account. An Azure AI Search indexer for each document type
ingests the blobs into its index.

## How it works

```mermaid
flowchart LR
    Admin -->|events| EventGrid[Event Grid]
    Publisher -->|events| EventGrid
    EventGrid -->|event queues| EventHandlers[Event handlers]
    EventHandlers -->|command queues| CommandHandlers[Command handlers]
    ContentApi[Content API] -->|document content| CommandHandlers
    CommandHandlers -->|upload or remove blobs| Storage
    CommandHandlers -->|run| Indexers
    Storage -->|blobs| Indexers

    subgraph Storage[Search storage account]
        ReleaseDocuments[(Release documents container)]
        DataSetDocuments[(Data set documents container)]
    end

    subgraph AzureAISearch[Azure AI Search]
        Indexers --> Indexes[(Indexes)]
    end
```

1. The Admin or Publisher raises an Event Grid event, such as when a release version has been published. Event Grid
   delivers it to a queue.
2. An event handler decides which documents are affected, and queues commands to refresh or remove them.
3. A command handler uploads or removes the blobs, getting the content of the documents from the Content API.
4. The indexers update the search indexes from the blobs. Command handlers run the indexer for the document type after
   uploading documents or removing data set documents, and both indexers also run every 5 minutes on a schedule.

A refresh always uses the latest state from the Content API rather than the details in the event, so refreshing the same
documents more than once is harmless.

### Differences between the document types

A publication is archived when it's superseded by another publication which has a published release.

|                                     | Release documents                                                     | Data set documents                          |
|:------------------------------------|:----------------------------------------------------------------------|:--------------------------------------------|
| **Releases included:**              | Latest published release only                                         | All published releases                      |
| **When a publication is archived:** | Removed                                                               | Kept, and marked as superseded              |
| **Blob name:**                      | `{releaseId}`                                                         | `{publicationId}/{releaseId}/{fileId}.json` |
| **Blob content:**                   | HTML, with blob metadata for the other properties mapped to the index | JSON                                        |

## Event handlers

These are in `Functions/EventHandlers`. Release documents are only refreshed if the publication isn't archived.

| Event                                            | Raised when                                                                                 | Release documents                                                                   | Data set documents                                                                                    |
|:-------------------------------------------------|:--------------------------------------------------------------------------------------------|:------------------------------------------------------------------------------------|:------------------------------------------------------------------------------------------------------|
| `release-version-published`                      | A release version is published.                                                             | Refreshed if it's for the latest release. Any previous latest release's is removed. | Refreshed for the release, or for the whole publication if a different release has become the latest. |
| `release-changed`                                | The title or slug of a published release changes.                                           | Refreshed                                                                           | Refreshed for the release                                                                             |
| `publication-changed`                            | The title, slug, summary or theme of a published publication changes.                       | Refreshed                                                                           | Refreshed for the publication                                                                         |
| `publication-latest-published-release-reordered` | Reordering a publication's releases changes which one is the latest.                        | Refreshed, and the previous latest release's is removed                             | Refreshed for the publication                                                                         |
| `publication-archived`                           | A publication becomes archived.                                                             | Removed                                                                             | Refreshed for the publication, to mark them as superseded                                             |
| `publication-restored`                           | A publication is no longer archived.                                                        | Refreshed                                                                           | Refreshed for the publication, so they're no longer marked as superseded                              |
| `publication-deleted`                            | A publication is deleted as part of deleting its theme, which isn't possible in Production. | Removed                                                                             | Removed                                                                                               |
| `theme-changed`                                  | A theme is updated.                                                                         | Refreshed for every publication in the theme                                        | Refreshed for every publication in the theme                                                          |

## Command handlers

These are in `Functions/CommandHandlers`. The full reset functions are there too, and are covered under
[Resetting the documents](#resetting-the-documents).

| Function                             | Purpose                                                                                                      |
|:-------------------------------------|:-------------------------------------------------------------------------------------------------------------|
| `RefreshReleaseDocument`             | Uploads the release document of a publication's latest release.                                              |
| `RefreshPublicationDataSetDocuments` | Uploads the data set documents of all of a publication's releases, and removes any it should no longer have. |
| `RefreshReleaseDataSetDocuments`     | Uploads the data set documents of a release, and removes any it should no longer have.                       |
| `ReindexReleaseDocuments`            | Runs the release indexer. Triggered after a release document is uploaded.                                    |
| `ReindexDataSetDocuments`            | Runs the data set indexer. Triggered after data set documents are uploaded or removed.                       |
| `RemovePublicationReleaseDocuments`  | Removes any release documents of a publication.                                                              |
| `RemoveReleaseDocument`              | Removes the release document of a release.                                                                   |
| `RemoveDataSetDocuments`             | Removes the data set documents of a publication, a release, or a single data file.                           |

### Removing documents from the search indexes

The Function App only deletes blobs. It never deletes anything from the search indexes directly, and an indexer doesn't
notice that a blob has gone by default. Without anything else in place, deleted documents would stay in the search
results.

This is handled by
[native blob soft delete](https://learn.microsoft.com/azure/search/search-how-to-index-azure-blob-changed-deleted#native-blob-soft-delete).
The storage account keeps deleted blobs in a soft deleted state for 7 days. When an indexer runs and
finds a soft deleted blob, it removes the matching document from the index.

For this to keep working:

- Soft delete must stay enabled on the Search storage account, and blob versioning must stay disabled.
- The index key must come from a blob property (a standard field such as its name) or blob metadata (custom values set
  when uploading it), not just the blob's content. Release documents use the `metadata_storage_name` property as the key,
  which is the name of the blob. Data set documents use `fileId`, which is why it's written to the blob's metadata as well
  as the JSON.

Removing a release document doesn't trigger `ReindexReleaseDocuments`, so it stays in the index until the indexer's next
scheduled run, within 5 minutes.

## Content API

The Function App has no access to the database. It gets everything it needs from the Content API:

- Endpoints ending in `/searchable` return the content of the documents. There's one for the latest release of a
  publication, and others for the data sets of a publication or release.
- Endpoints beginning with `/api/releases/searchable/` and `/api/data-sets/searchable/` list what should have documents.
  They're used by the full resets, the document checks, and when a theme changes.

It also uses a few endpoints which aren't specific to search, to list the ids of a publication's releases, get the
summary of a release version, and check that the Content API is available as part of `FullHealthCheck`.

## HTTP endpoints

These are for checking and repairing the documents by hand.

### Health checks

| Method | Route                       | Purpose                                                                                             |
|:-------|:----------------------------|:----------------------------------------------------------------------------------------------------|
| GET    | `/api/HealthCheck`          | Confirms the Function App is running.                                                               |
| GET    | `/api/FullHealthCheck`      | In addition to the standard health check, checks the Content API, blob storage and Azure AI Search. |
| GET    | `/api/ReleaseDocumentCheck` | Compares the release document blobs with those expected.                                            |
| GET    | `/api/DataSetDocumentCheck` | Compares the data set document blobs with those expected.                                           |

#### Checking the documents

`ReleaseDocumentCheck` and `DataSetDocumentCheck` call the Content API to retrieve a list of the documents which should
exist, and compare it with the blobs in storage. Both checks are read-only.

The report includes the number of blobs found and the number expected, and lists the blobs which are missing
(`missingBlobs`) and the blobs which shouldn't be there (`extraneousBlobs`). Both lists are empty when the blobs are
correct.

The checks compare blob names only. They don't detect a blob whose content is out of date, or a difference between the
blobs and the search index.

### Maintenance

| Method | Route                            | Purpose                                                              |
|:-------|:---------------------------------|:---------------------------------------------------------------------|
| POST   | `/api/FullReleaseDocumentsReset` | Removes all release documents and queues commands to recreate them.  |
| POST   | `/api/FullDataSetDocumentsReset` | Removes all data set documents and queues commands to recreate them. |

#### Resetting the documents

Use a reset when a check reports missing or extra blobs, or when documents are known to be out of date, for example
after a change to the content of the documents has been deployed.

Both resets work the same way:

1. Get the list of publications from the Content API. If this fails nothing is removed.
2. Remove every blob in the container.
3. Queue one refresh command per publication.

They respond with the number of blobs removed and the number of publications queued for a refresh:

```json
{
  "removedBlobCount": 1234,
  "publicationCount": 321
}
```

Each refresh command creates the documents of its publication again and causes the indexer to run.

To confirm a reset has finished, call `ReleaseDocumentCheck` or `DataSetDocumentCheck` and check that no blobs are missing
or extra.

#### Resetting an indexer

A document reset rewrites every blob, so the indexer picks all of them up without needing to be reset itself.

If the index still differs from the blobs after a document reset, reset and run the indexer in the Azure portal as a
fallback.

## Testing

Changes tend to be tested directly in an Azure environment rather than locally. There's no Event Grid locally, so events
raised by the Admin and Publisher never reach the Function App.

### Integration tests

The `Content.Search.FunctionApp.Tests` project includes integration tests for the Content API, blob storage and Azure AI
Search clients, and for some of the health checks. They call real services, so they're skipped by default. They're
useful for trying out a client by hand, for example to see what a Content API endpoint returns.

To run one:

1. Replace the placeholder values at the top of the test class, such as the Content API base address.
2. Change any publication slug, release slug or theme id in the test to one which exists in that environment.
3. Remove the `Skip` argument from the test's `Fact` attribute.

Don't commit these changes. Take care over which environment you choose, as some tests
delete blobs from the container they're given, or run or reset an indexer.
