#nullable enable
using GovUk.Education.ExploreEducationStatistics.Common.Database;
using GovUk.Education.ExploreEducationStatistics.Common.Extensions;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Model.Data;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Utils;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Extensions;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Models;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;
using Microsoft.Extensions.Logging;
using static GovUk.Education.ExploreEducationStatistics.Common.Services.CollectionUtils;
using static GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.ValidationErrorMessages;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;

public enum ValidationErrorMessages
{
    [EnumLabelValue("Metafile is missing expected column")]
    MetaFileMissingExpectedColumn,

    [EnumLabelValue("Metafile has invalid values")]
    MetaFileHasInvalidValues,

    [EnumLabelValue("Metafile has invalid number of columns")]
    MetaFileHasInvalidNumberOfColumns,

    [EnumLabelValue("Metafile must be a csv file")]
    MetaFileMustBeCsvFile,

    [EnumLabelValue("Datafile is missing expected column")]
    DataFileMissingExpectedColumn,

    [EnumLabelValue("Datafile has invalid number of columns")]
    DataFileHasInvalidNumberOfColumns,

    [EnumLabelValue("Datafile must be a csv file")]
    DataFileMustBeCsvFile,

    [EnumLabelValue("Campus must have a school, provider or institution")]
    CampusMissingParent,

    [EnumLabelValue("Only first 100 errors are shown")]
    FirstOneHundredErrors,
}

public class ValidatorService : IValidatorService
{
    private readonly ILogger<IValidatorService> _logger;
    private readonly IPrivateBlobStorageService _privateBlobStorageService;
    private readonly IFileTypeService _fileTypeService;
    private readonly IDataImportService _dataImportService;

    public ValidatorService(
        ILogger<ValidatorService> logger,
        IPrivateBlobStorageService privateBlobStorageService,
        IFileTypeService fileTypeService,
        IDataImportService dataImportService
    )
    {
        _logger = logger;
        _privateBlobStorageService = privateBlobStorageService;
        _fileTypeService = fileTypeService;
        _dataImportService = dataImportService;
    }

    /// <summary>
    /// Intervals at which to perform import status checks and updates.
    /// </summary>
    private const int Stage1RowCheck = 1000;

    private static readonly List<string> MandatoryObservationColumns = new()
    {
        "time_identifier",
        "time_period",
        "geographic_level",
    };

    public async Task<Either<List<DataImportError>, ProcessorStatistics>> Validate(Guid importId)
    {
        var import = await _dataImportService.GetImport(importId);

        _logger.LogInformation("Validating: {FileName}", import.File.Filename);

        await _dataImportService.UpdateStatus(import.Id, DataImportStatus.STAGE_1, 0);

        var dataFileStreamProvider = _privateBlobStorageService.GetDataFileStreamProvider(import);
        var metaFileStreamProvider = _privateBlobStorageService.GetMetadataFileStreamProvider(import);

        return await ValidateCsvFileType(metaFileStreamProvider, isMetaFile: true)
            .OnSuccess(() => ValidateCsvFileType(dataFileStreamProvider, isMetaFile: false))
            .OnSuccess(() => ValidateMetadataFile(import.MetaFile, metaFileStreamProvider))
            .OnSuccess(async _ =>
            {
                var dataFileColumnHeaders = await CsvUtils.GetCsvHeaders(dataFileStreamProvider);
                var dataFileTotalRows = await CsvUtils.GetTotalRows(dataFileStreamProvider);

                return await ValidateObservationHeaders(dataFileColumnHeaders)
                    .OnSuccess(() =>
                        ValidateAndCountObservations(
                                import,
                                dataFileColumnHeaders,
                                dataFileTotalRows,
                                dataFileStreamProvider
                            )
                            .OnSuccessDo(() =>
                                _logger.LogInformation("Validating: {FileName} complete", import.File.Filename)
                            )
                    );
            });
    }

    private async Task<Either<List<DataImportError>, Unit>> ValidateCsvFileType(
        Func<Task<Stream>> fileStreamProvider,
        bool isMetaFile
    )
    {
        await using var stream = await fileStreamProvider.Invoke();

        if (!await _fileTypeService.HasCsvFileType(stream))
        {
            return ListOf(
                isMetaFile
                    ? new DataImportError(MetaFileMustBeCsvFile.GetEnumLabel())
                    : new DataImportError(DataFileMustBeCsvFile.GetEnumLabel())
            );
        }

        return Unit.Instance;
    }

    private async Task<Either<List<DataImportError>, (List<string> columnHeaders, int totalRows)>> ValidateMetadataFile(
        File file,
        Func<Task<Stream>> fileStreamProvider
    )
    {
        _logger.LogDebug("Determining if CSV file {FileName} is correct shape", file.Filename);

        var csvHeaders = await CsvUtils.GetCsvHeaders(fileStreamProvider);

        var totalRows = 0;
        var errors = new List<DataImportError>();

        // Check for unexpected column names
        Array.ForEach(
            ImporterMetaService.RequiredMetaColumns,
            col =>
            {
                if (!csvHeaders.Contains(col))
                {
                    errors.Add(new DataImportError($"{MetaFileMissingExpectedColumn.GetEnumLabel()} : {col}"));
                }
            }
        );

        if (errors.Count > 0)
        {
            return errors;
        }

        var reader = new MetaDataFileReader(csvHeaders);

        var hasDefaultColumn = csvHeaders.Contains(MetaColumns.filter_default.ToString());
        var filterGroups = new List<string>();
        var filters = new List<string>();

        await CsvUtils.ForEachRow(
            fileStreamProvider,
            (cells, index, _) =>
            {
                totalRows++;

                if (cells.Count != csvHeaders.Count)
                {
                    var errorCode = MetaFileHasInvalidNumberOfColumns;
                    errors.Add(new DataImportError($"Error at data row {index + 1}: {errorCode.GetEnumLabel()}"));
                }

                try
                {
                    var row = reader.GetMetaRow(cells);

                    // TODO: Remove following two conditions for EES-5884
                    if (row.ColumnType == ColumnType.Filter)
                    {
                        filters.Add(row.ColumnName);
                    }

                    if (!string.IsNullOrWhiteSpace(row?.FilterGroupingColumn))
                    {
                        filterGroups.Add(row.FilterGroupingColumn);
                    }
                }
                catch (Exception e)
                {
                    errors.Add(
                        new DataImportError(
                            $"error at data row {index + 1}: {MetaFileHasInvalidValues.GetEnumLabel()} : {e.Message}"
                        )
                    );
                }
            }
        );

        // EES-5860 resolved a bug introduced as part of EES-4735, but doesn't include support for filter hierarchies.
        // The following condition prevents publishers from uploading data sets which would cause the importer to fail.
        // EES-5884 aims to implement hierarchy support, after which this condition should be removed.
        if (hasDefaultColumn && filterGroups.Any(filters.Contains))
        {
            errors.Add(
                new DataImportError("The filter_default column cannot be used in conjunction with filter hierarchies")
            );
        }

        if (errors.Count > 0)
        {
            _logger.LogDebug(
                "CSV metadata file {FileName} is invalid - {Errors}",
                file.Filename,
                errors.JoinToString()
            );
            return errors;
        }

        _logger.LogDebug("CSV metadata file {FileName} is valid", file.Filename);

        return (csvHeaders, totalRows);
    }

    private static Task<Either<List<DataImportError>, Unit>> ValidateObservationHeaders(List<string> cols)
    {
        var errors = new List<DataImportError>();

        foreach (var mandatoryCol in MandatoryObservationColumns)
        {
            if (!cols.Contains(mandatoryCol))
            {
                errors.Add(new DataImportError($"{DataFileMissingExpectedColumn.GetEnumLabel()} : {mandatoryCol}"));
            }

            if (errors.Count == 100)
            {
                errors.Add(new DataImportError(FirstOneHundredErrors.GetEnumLabel()));
                break;
            }
        }

        return Task.FromResult<Either<List<DataImportError>, Unit>>(errors.Count > 0 ? errors : Unit.Instance);
    }

    private async Task<Either<List<DataImportError>, ProcessorStatistics>> ValidateAndCountObservations(
        DataImport import,
        List<string> csvHeaders,
        int totalRows,
        Func<Task<Stream>> dataFileStreamProvider
    )
    {
        var rowCountByGeographicLevel = new Dictionary<GeographicLevel, int>();
        var errors = new List<DataImportError>();

        var fixedInformationReader = new FixedInformationDataFileReader(csvHeaders);

        await CsvUtils.ForEachRow(
            dataFileStreamProvider,
            async (rowValues, index, _) =>
            {
                if (errors.Count == 100)
                {
                    errors.Add(new DataImportError(FirstOneHundredErrors.GetEnumLabel()));
                    return false;
                }

                if (rowValues.Count != csvHeaders.Count)
                {
                    errors.Add(
                        new DataImportError(
                            $"Error at row {index + 1}: cell count {rowValues.Count} "
                                + $"does not match column header count of {csvHeaders.Count}"
                        )
                    );
                    return true;
                }

                if (index % Stage1RowCheck == 0)
                {
                    var currentStatus = await _dataImportService.GetImportStatus(import.Id);

                    if (currentStatus.IsFinishedOrAborting())
                    {
                        _logger.LogInformation(
                            "Import for {FileName} has finished or is being aborted, "
                                + "so finishing importing Filters and Locations early",
                            import.File.Filename
                        );
                        return false;
                    }
                }

                try
                {
                    fixedInformationReader.GetTimeIdentifier(rowValues);
                    fixedInformationReader.GetYear(rowValues);

                    var level = fixedInformationReader.GetGeographicLevel(rowValues);

                    // TODO EES-7939: Check with the team whether this is the right place for this validation.
                    // The importer mostly validates file structure, whereas this is a rule about the data itself,
                    // which might be better left to the screener (EES-7940).
                    if (level == GeographicLevel.Campus && !HasCampusParent(fixedInformationReader, rowValues))
                    {
                        errors.Add(
                            new DataImportError($"Error at row {index + 1}: {CampusMissingParent.GetEnumLabel()}")
                        );
                    }

                    if (rowCountByGeographicLevel.ContainsKey(level))
                    {
                        rowCountByGeographicLevel[level]++;
                    }
                    else
                    {
                        rowCountByGeographicLevel.Add(level, 1);
                    }
                }
                catch (Exception e)
                {
                    errors.Add(new DataImportError($"Error at row {index + 1}: {e.Message}"));
                }

                if (index % Stage1RowCheck == 0)
                {
                    await _dataImportService.UpdateStatus(
                        import.Id,
                        DataImportStatus.STAGE_1,
                        (double)index / totalRows * 100
                    );
                }

                return true;
            }
        );

        if (errors.Count > 0)
        {
            _logger.LogDebug(
                "{ErrorCount} errors fond whilst validating {FileName}",
                errors.Count,
                import.File.Filename
            );
            return errors;
        }

        await _dataImportService.UpdateStatus(import.Id, DataImportStatus.STAGE_1, 100);

        return new ProcessorStatistics(
            TotalRowCount: totalRows,
            ImportableRowCount: GetImportableRowCount(rowCountByGeographicLevel),
            GeographicLevels: rowCountByGeographicLevel.Keys.ToHashSet()
        );
    }

    private static bool HasCampusParent(FixedInformationDataFileReader reader, IReadOnlyList<string> rowValues)
    {
        var location = reader.GetLocation(rowValues);

        return location.School is not null || location.Provider is not null || location.Institution is not null;
    }

    private static int GetImportableRowCount(Dictionary<GeographicLevel, int> rowCountByGeographicLevel)
    {
        if (rowCountByGeographicLevel.Keys.ToList().IsSoleGeographicLevel())
        {
            return rowCountByGeographicLevel.Values.Sum();
        }

        // Exclude the counts of any 'solo' levels.
        // Those rows will be ignored since they are not being imported exclusively.
        return rowCountByGeographicLevel.Sum(pair => pair.Key.IsSoloImportableLevel() ? 0 : pair.Value);
    }
}
