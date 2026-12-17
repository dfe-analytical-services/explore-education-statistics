#nullable enable
using System.Diagnostics.CodeAnalysis;
using GovUk.Education.ExploreEducationStatistics.Admin.ViewModels;
using GovUk.Education.ExploreEducationStatistics.Common.Converters;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using FileInfo = GovUk.Education.ExploreEducationStatistics.Common.Model.FileInfo;

namespace GovUk.Education.ExploreEducationStatistics.Admin.Models;

public record DataFileInfo : FileInfo
{
    public override FileType Type { get; set; } = FileType.Data;

    public Guid? MetaFileId { get; set; }

    public string MetaFileName { get; set; } = string.Empty;

    public int? Rows { get; set; }

    public Guid? ReplacedByDataSetUploadId { get; set; }

    public Guid? ReplacedByDataFileId { get; set; }

    public bool ReplacementInProgress => ReplacedByDataSetUploadId != null || ReplacedByDataFileId != null;

    public ReplacementDataFileInfo? ReplacedByDataFile { get; set; }

    [JsonConverter(typeof(EnumToEnumValueJsonConverter<DataImportStatus>))]
    public DataImportStatus Status { get; set; }

    public DataFilePermissions Permissions { get; set; } = new();

    /// <summary>
    /// Identifies if the data file is compatible for use as a public API data set.
    /// </summary>
    /// <remarks>A null value indicates that the file has not been screened. This occurs when the data set existed prior to the integrated screener being introduced.</remarks>
    public bool? PublicApiCompatible { get; set; }

    public Guid? PublicApiDataSetId { get; set; }

    /// <summary>Null unless it's a rolled-over data file that hasn't graduated yet.</summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public RolloverDataFileStatus? RolloverStatus { get; set; }

    public string? PublicApiDataSetVersion { get; set; }

    public DataFileInfo() { }

    [SetsRequiredMembers]
    public DataFileInfo(
        ReleaseFile releaseFile,
        DataImport dataImport,
        DataSetUpload? replacingDataSetUpload,
        DataFilePermissions permissions,
        RolloverDataFileStatus? rolloverStatus
    )
    {
        Id = releaseFile.FileId;
        FileName = releaseFile.File.Filename;
        Name = releaseFile.Name ?? "Unknown";
        Size = releaseFile.File.DisplaySize();
        MetaFileId = dataImport.MetaFile.Id;
        MetaFileName = dataImport.MetaFile.Filename;
        ReplacedByDataFileId = releaseFile.File.ReplacedById;
        ReplacedByDataFile = null;
        ReplacedByDataSetUploadId = replacingDataSetUpload?.Id;
        Rows = dataImport.TotalRows;
        UserName = releaseFile.File.CreatedBy?.Email ?? "";
        Status = dataImport.Status;
        Created = releaseFile.File.Created;
        Permissions = permissions;
        PublicApiCompatible = releaseFile.PublicApiCompatible;
        PublicApiDataSetId = releaseFile.PublicApiDataSetId;
        PublicApiDataSetVersion = releaseFile.PublicApiDataSetVersionString;
        RolloverStatus = rolloverStatus;
    }
}

public record ReplacementDataFileInfo : DataFileInfo
{
    public bool HasValidReplacementPlan { get; set; }

    [SetsRequiredMembers]
    public ReplacementDataFileInfo(
        ReleaseFile releaseFile,
        DataImport dataImport,
        DataSetUpload? replacingDataSetUpload,
        DataFilePermissions permissions,
        bool hasValidReplacementPlan
    )
        // A replacement is never rolled over itself: only the file it's replacing can have a review item.
        : base(releaseFile, dataImport, replacingDataSetUpload, permissions, rolloverStatus: null)
    {
        HasValidReplacementPlan = hasValidReplacementPlan;
    }
}
