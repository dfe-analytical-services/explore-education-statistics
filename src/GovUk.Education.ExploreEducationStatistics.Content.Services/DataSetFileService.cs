using System.Globalization;
using CsvHelper;
using GovUk.Education.ExploreEducationStatistics.Analytics.Common.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Options;
using GovUk.Education.ExploreEducationStatistics.Common.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Database;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Predicates;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Content.Services.Requests;
using GovUk.Education.ExploreEducationStatistics.Content.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Data.Model.Repository.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Data.Services.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReleaseVersion = GovUk.Education.ExploreEducationStatistics.Content.Model.ReleaseVersion;

namespace GovUk.Education.ExploreEducationStatistics.Content.Services;

public class DataSetFileService(
    ContentDbContext contentDbContext,
    IReleaseVersionRepository releaseVersionRepository,
    IReleaseFileBlobService releaseFileBlobStorageService,
    IFootnoteRepository footnoteRepository,
    IAnalyticsManager analyticsManager,
    IOptions<TenantOptions> tenantOptions,
    ILogger<DataSetFileService> logger
) : IDataSetFileService
{
    public async Task<Either<ActionResult, List<DataSetSitemapItemViewModel>>> ListSitemapItems(
        CancellationToken cancellationToken = default
    )
    {
        var latestReleaseVersions = contentDbContext.ReleaseVersions.LatestReleaseVersions(publishedOnly: true);

        var latestReleaseFiles = contentDbContext
            .ReleaseFiles.AsNoTracking()
            .OfFileType(FileType.Data)
            .HavingNoDataReplacementInProgress()
            .HavingTenant(tenantOptions.Value.Key)
            .HavingLatestPublishedReleaseVersions(latestReleaseVersions);

        return await latestReleaseFiles
            .Select(rf => new DataSetSitemapItemViewModel
            {
                Id = rf.File.DataSetFileId!.Value.ToString(),
                LastModified = rf.Published,
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Either<ActionResult, DataSetFileViewModel>> GetDataSetFile(
        Guid dataSetFileId,
        CancellationToken cancellationToken
    )
    {
        var releaseFile = await contentDbContext
            .ReleaseFiles.Include(rf => rf.ReleaseVersion.Release.Publication.Theme)
            .Include(rf => rf.ReleaseVersion.Release.Publication.SupersededBy)
            .Include(rf => rf.ReleaseVersion.PublishingOrganisations)
            .Include(rf => rf.File.DataSetFileVersionGeographicLevels)
            .Where(rf =>
                rf.File.DataSetFileId == dataSetFileId
                && rf.ReleaseVersion.Published.HasValue
                && DateTimeOffset.UtcNow >= rf.ReleaseVersion.Published.Value
            )
            .OrderByDescending(rf => rf.ReleaseVersion.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (
            releaseFile == null
            || !await releaseVersionRepository.IsLatestPublishedReleaseVersion(
                releaseFile.ReleaseVersionId,
                cancellationToken
            )
        )
        {
            return new NotFoundResult();
        }

        var dataCsvPreviewResult = await GetDataCsvPreview(
            releaseFile: releaseFile,
            cancellationToken: cancellationToken
        );

        if (dataCsvPreviewResult.IsLeft)
        {
            return dataCsvPreviewResult.Left;
        }

        var variables = GetVariables(releaseFile.File.DataSetFileMeta!);

        var footnotes = await footnoteRepository.GetFootnotes(releaseFile.ReleaseVersionId, releaseFile.File.SubjectId);

        return new DataSetFileViewModel
        {
            Id = releaseFile.File.DataSetFileId!.Value, // we ensure this is set when fetching releaseFile
            Title = releaseFile.Name ?? string.Empty,
            Summary = releaseFile.Summary ?? string.Empty,
            Release = new DataSetFileReleaseViewModel
            {
                Id = releaseFile.ReleaseVersionId,
                Title = releaseFile.ReleaseVersion.Release.Title,
                Slug = releaseFile.ReleaseVersion.Release.Slug,
                Type = releaseFile.ReleaseVersion.Type,
                IsLatestPublishedRelease =
                    releaseFile.ReleaseVersion.Release.Publication.LatestPublishedReleaseVersionId
                    == releaseFile.ReleaseVersionId,
                IsSuperseded =
                    releaseFile.ReleaseVersion.Release.Publication.SupersededBy != null
                    && releaseFile.ReleaseVersion.Release.Publication.SupersededBy.LatestPublishedReleaseVersionId
                        != null,
                Published = releaseFile.ReleaseVersion.PublishedDisplayDate!.Value,
                LastUpdated = releaseFile.Published!.Value,
                Publication = new DataSetFilePublicationViewModel
                {
                    Id = releaseFile.ReleaseVersion.Release.Publication.Id,
                    Title = releaseFile.ReleaseVersion.Release.Publication.Title,
                    Slug = releaseFile.ReleaseVersion.Release.Publication.Slug,
                    ThemeTitle = releaseFile.ReleaseVersion.Release.Publication.Theme.Title,
                },
                PublishingOrganisations = releaseFile
                    .ReleaseVersion.PublishingOrganisations.OrderByTitleWithDepartmentForEducationFirst()
                    .Select(DataSetFileOrganisationViewModel.FromModel)
                    .ToList(),
            },
            File = new DataSetFileFileViewModel
            {
                Id = releaseFile.FileId,
                Name = releaseFile.File.Filename,
                Size = releaseFile.File.DisplaySize(),
                Meta = BuildDataSetFileMetaViewModel(
                    releaseFile.File.SubjectId,
                    releaseFile.File.DataSetFileVersionGeographicLevels,
                    releaseFile.File.DataSetFileMeta,
                    releaseFile.FilterSequence,
                    releaseFile.IndicatorSequence
                ),
                DataCsvPreview = dataCsvPreviewResult.Right,
                Variables = variables,
                SubjectId = releaseFile.File.SubjectId!.Value,
            },
            Footnotes = FootnotesViewModelBuilder.BuildFootnotes(footnotes),
            Api = BuildDataSetFileApiViewModel(releaseFile),
        };
    }

    public async Task<ActionResult> DownloadDataSetFile(Guid dataSetFileId, CancellationToken cancellationToken)
    {
        var releaseFile = await contentDbContext
            .ReleaseFiles.Include(rf => rf.File)
            .Include(rf => rf.ReleaseVersion.Release.Publication)
            .Where(rf =>
                rf.File.DataSetFileId == dataSetFileId
                && rf.ReleaseVersion.Published.HasValue
                && DateTimeOffset.UtcNow >= rf.ReleaseVersion.Published.Value
            )
            .OrderByDescending(rf => rf.ReleaseVersion.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (
            releaseFile == null
            || !await releaseVersionRepository.IsLatestPublishedReleaseVersion(
                releaseFile.ReleaseVersionId,
                cancellationToken
            )
        )
        {
            return new NotFoundResult();
        }

        await RecordCsvDownloadAnalytics(releaseFile, cancellationToken);

        var streamResult = await releaseFileBlobStorageService.GetDownloadStream(
            releaseFile: releaseFile,
            cancellationToken: cancellationToken
        );

        if (streamResult.IsLeft)
        {
            return streamResult.Left;
        }

        return new FileStreamResult(streamResult.Right, "text/csv") { FileDownloadName = releaseFile.File.Filename };
    }

    private static DataSetFileMetaViewModel BuildDataSetFileMetaViewModel(
        Guid? subjectId,
        List<DataSetFileVersionGeographicLevel> dataSetFileVersionGeographicLevels,
        DataSetFileMeta? meta,
        List<FilterSequenceEntry>? filterSequence,
        List<IndicatorGroupSequenceEntry>? indicatorGroupSequence
    )
    {
        if (meta == null)
        {
            throw new InvalidDataException($"DataSetMeta should not be null. SubjectId: {subjectId}");
        }

        return new DataSetFileMetaViewModel
        {
            NumDataFileRows = meta.NumDataFileRows,
            GeographicLevels = dataSetFileVersionGeographicLevels
                .Where(gl => !gl.CsvOnly)
                .Select(gl => gl.GeographicLevel.GetEnumLabel())
                .ToList(),
            GeographicLevelsCsvOnly = dataSetFileVersionGeographicLevels
                .Where(gl => gl.CsvOnly)
                .Select(gl => gl.GeographicLevel.GetEnumLabel())
                .Order()
                .ToList(),
            TimePeriodRange = new DataSetFileTimePeriodRangeViewModel
            {
                From = meta.TimePeriodRange.Start.ToLabel(),
                To = meta.TimePeriodRange.End.ToLabel(),
            },
            Filters = DataSetFileMetaUtils.GetOrderedFilters(meta.Filters, filterSequence),
            Indicators = DataSetFileMetaUtils.GetOrderedIndicators(meta.Indicators, indicatorGroupSequence),
        };
    }

    private async Task<Either<ActionResult, DataSetFileCsvPreviewViewModel>> GetDataCsvPreview(
        ReleaseFile releaseFile,
        CancellationToken cancellationToken
    )
    {
        var streamResult = await releaseFileBlobStorageService.GetDownloadStream(
            releaseFile: releaseFile,
            cancellationToken: cancellationToken
        );

        if (streamResult.IsLeft)
        {
            return streamResult.Left;
        }

        await using var stream = streamResult.Right;
        using var streamReader = new StreamReader(stream);
        using var csvReader = new CsvReader(streamReader, CultureInfo.InvariantCulture);
        await csvReader.ReadAsync();
        csvReader.ReadHeader();
        var headers = csvReader.HeaderRecord?.ToList() ?? new List<string>();

        using var csvDataReader = new CsvDataReader(csvReader);
        var rows = new List<List<string>>();
        var lastLine = false; // assume one line of data in CSV

        // Fetch first five data rows only. If there are less, fetch what you can
        for (var i = 0; i < 5 && !lastLine; i++)
        {
            var cellsPerRow = csvDataReader.FieldCount;

            var row = Enumerable.Range(0, cellsPerRow).Select(csvReader.GetField<string>).ToList();

            rows.Add(row);

            lastLine = !await csvReader.ReadAsync();
        }

        return new DataSetFileCsvPreviewViewModel { Headers = headers, Rows = rows };
    }

    private List<LabelValue> GetVariables(DataSetFileMeta meta)
    {
        var filterVariables = meta
            .Filters.Select(filter => new LabelValue(
                string.IsNullOrWhiteSpace(filter.Hint) ? filter.Label : $"{filter.Label} - {filter.Hint}",
                filter.ColumnName
            ))
            .ToList();
        var indicatorVariables = meta.Indicators.Select(indicator => new LabelValue(
            indicator.Label,
            indicator.ColumnName
        ));
        return filterVariables.Concat(indicatorVariables).OrderBy(variable => variable.Value).ToList();
    }

    private static DataSetFileApiViewModel? BuildDataSetFileApiViewModel(ReleaseFile releaseFile)
    {
        if (releaseFile.PublicApiDataSetId is null || releaseFile.PublicApiDataSetVersion is null)
        {
            return null;
        }

        return new DataSetFileApiViewModel
        {
            Id = releaseFile.PublicApiDataSetId.Value,
            Version = releaseFile.PublicApiDataSetVersionString!,
        };
    }

    private async Task RecordCsvDownloadAnalytics(ReleaseFile releaseFile, CancellationToken cancellationToken)
    {
        var subjectId = releaseFile.File.SubjectId;

        if (!subjectId.HasValue)
        {
            logger.LogWarning(
                "ReleaseFile does not have a SubjectId set. ReleaseId: {ReleaseVersionId} FileId: {FileId}",
                releaseFile.ReleaseVersionId,
                releaseFile.FileId
            );
            return;
        }

        try
        {
            await analyticsManager.Add(
                new CaptureCsvDownloadRequest(
                    releaseFile.ReleaseVersion.Release.Publication.Title,
                    releaseFile.ReleaseVersionId,
                    releaseFile.ReleaseVersion.Release.Title,
                    releaseFile.ReleaseVersion.Release.Label,
                    subjectId.Value,
                    releaseFile.Name ?? "No data set title"
                ),
                cancellationToken
            );
        }
        catch (Exception e)
        {
            logger.LogError(
                exception: e,
                message: "Error whilst capturing csv download analytics for subject {SubjectId}",
                subjectId
            );
        }
    }
}

internal static class ReleaseFileQueryableExtensions
{
    internal static IQueryable<ReleaseFile> OfFileType(this IQueryable<ReleaseFile> query, FileType fileType)
    {
        return query.Where(rf => rf.File.Type == fileType);
    }

    /// <summary>
    /// Restricts release files to those whose publication's theme belongs to the given tenant.
    /// </summary>
    internal static IQueryable<ReleaseFile> HavingTenant(this IQueryable<ReleaseFile> query, string tenant)
    {
        return query.Where(rf => rf.ReleaseVersion.Release.Publication.Theme.Tenant == tenant);
    }

    internal static IQueryable<ReleaseFile> HavingNoDataReplacementInProgress(this IQueryable<ReleaseFile> query)
    {
        return query.Where(rf => rf.File.ReplacingId == null);
    }

    internal static IQueryable<ReleaseFile> HavingLatestPublishedReleaseVersions(
        this IQueryable<ReleaseFile> query,
        IQueryable<ReleaseVersion> latestPublishedReleaseVersions
    )
    {
        // Restrict data set files to be for *any* latest published release version
        return query.Join(latestPublishedReleaseVersions, rf => rf.ReleaseVersionId, rv => rv.Id, (rf, _) => rf);
    }
}
