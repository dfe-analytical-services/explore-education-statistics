#nullable enable
using System.Reflection;
using GovUk.Education.ExploreEducationStatistics.Common.Model;
using GovUk.Education.ExploreEducationStatistics.Common.Services;
using GovUk.Education.ExploreEducationStatistics.Common.Services.Interfaces;
using GovUk.Education.ExploreEducationStatistics.Common.Tests.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Model;
using GovUk.Education.ExploreEducationStatistics.Content.Model.Extensions;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services;
using GovUk.Education.ExploreEducationStatistics.Data.Processor.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using static GovUk.Education.ExploreEducationStatistics.Common.BlobContainers;
using static GovUk.Education.ExploreEducationStatistics.Common.Tests.Utils.MockUtils;
using static Moq.MockBehavior;
using File = GovUk.Education.ExploreEducationStatistics.Content.Model.File;

namespace GovUk.Education.ExploreEducationStatistics.Data.Processor.Tests.Services;

public class ValidatorServiceTests
{
    public class ValidateTests : ValidatorServiceTests
    {
        [Fact]
        public async Task CampusRowsMissingParent_ReturnsErrorForEachRow()
        {
            var result = await Validate("campus-rows-missing-parent");

            // Rows with a school, provider or institution are valid.
            Assert.Equal(
                [
                    "Error at row 4: Campus must have a school, provider or institution",
                    "Error at row 5: Campus must have a school, provider or institution",
                ],
                result.AssertLeft().Select(error => error.Message)
            );
        }

        [Fact]
        public async Task CampusRowsWithNoParentColumns_ReturnsError()
        {
            var result = await Validate("campus-rows-no-parent-columns");

            var error = Assert.Single(result.AssertLeft());
            Assert.Equal("Error at row 1: Campus must have a school, provider or institution", error.Message);
        }
    }

    private static async Task<Either<List<DataImportError>, ProcessorStatistics>> Validate(string fileName)
    {
        var import = new DataImport
        {
            Id = Guid.NewGuid(),
            SubjectId = Guid.NewGuid(),
            File = new File
            {
                Id = Guid.NewGuid(),
                Filename = $"{fileName}.csv",
                Type = FileType.Data,
            },
            MetaFile = new File
            {
                Id = Guid.NewGuid(),
                Filename = $"{fileName}.meta.csv",
                Type = FileType.Metadata,
            },
            Status = DataImportStatus.STAGE_1,
        };

        var resourcesPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "Resources");

        var privateBlobStorageService = new Mock<IPrivateBlobStorageService>(Strict);

        privateBlobStorageService.SetupGetDownloadStreamWithFilePath(
            PrivateReleaseFiles,
            import.File.Path(),
            Path.Combine(resourcesPath, import.File.Filename)
        );

        privateBlobStorageService.SetupGetDownloadStreamWithFilePath(
            PrivateReleaseFiles,
            import.MetaFile.Path(),
            Path.Combine(resourcesPath, import.MetaFile.Filename)
        );

        var dataImportService = new Mock<IDataImportService>(Strict);

        dataImportService.Setup(s => s.GetImport(import.Id)).ReturnsAsync(import);
        dataImportService.Setup(s => s.GetImportStatus(import.Id)).ReturnsAsync(DataImportStatus.STAGE_1);
        dataImportService
            .Setup(s => s.UpdateStatus(import.Id, DataImportStatus.STAGE_1, It.IsAny<double>()))
            .Returns(Task.CompletedTask);

        var service = new ValidatorService(
            Mock.Of<ILogger<ValidatorService>>(),
            privateBlobStorageService.Object,
            new FileTypeService(new ConfigurationBuilder().Build()),
            dataImportService.Object
        );

        var result = await service.Validate(import.Id);

        VerifyAllMocks(privateBlobStorageService, dataImportService);

        return result;
    }
}
