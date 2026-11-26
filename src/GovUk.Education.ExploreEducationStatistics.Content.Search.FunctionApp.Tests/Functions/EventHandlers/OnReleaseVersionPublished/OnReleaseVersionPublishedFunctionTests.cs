using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshPublicationDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDataSetDocuments.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RefreshReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.CommandHandlers.RemoveReleaseDocument.Dto;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseVersionPublished;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Functions.EventHandlers.OnReleaseVersionPublished.Dtos;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Services.Core;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.TheoryDataHelpers;
using Microsoft.Extensions.Logging.Abstractions;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Functions.EventHandlers.OnReleaseVersionPublished;

public abstract class OnReleaseVersionPublishedFunctionTests
{
    private static OnReleaseVersionPublishedFunction GetSut() =>
        new(new EventGridEventHandler(new NullLogger<EventGridEventHandler>()));

    private static async Task<OnReleaseVersionPublishedOutput> PublishEvent(ReleaseVersionPublishedEventDto payload)
    {
        var eventGridEvent = new EventGridEventBuilder().WithPayload(payload).Build();
        return await GetSut().OnReleaseVersionPublished(eventGridEvent, new FunctionContextMockBuilder().Build());
    }

    public class PayloadValidityTests : OnReleaseVersionPublishedFunctionTests
    {
        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Guids), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainReleaseVersionId_ThenNoMessagesAreReturned(Guid? blankGuid) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    ReleaseVersionId = blankGuid,
                }
            );

        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Guids), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainReleaseId_ThenNoMessagesAreReturned(Guid? blankGuid) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    ReleaseId = blankGuid,
                }
            );

        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainReleaseSlug_ThenNoMessagesAreReturned(string? blankString) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    ReleaseSlug = blankString,
                }
            );

        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Guids), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainPublicationId_ThenNoMessagesAreReturned(Guid? blankGuid) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    PublicationId = blankGuid,
                }
            );

        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Strings), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainPublicationSlug_ThenNoMessagesAreReturned(string? blankString) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    PublicationSlug = blankString,
                }
            );

        [Theory]
        [MemberData(nameof(TheoryDatas.Blank.Guids), MemberType = typeof(TheoryDatas.Blank))]
        public async Task WhenPayloadDoesNotContainLatestPublishedReleaseId_ThenNoMessagesAreReturned(
            Guid? blankGuid
        ) =>
            await AssertNoMessagesAreReturned(
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease with
                {
                    LatestPublishedReleaseId = blankGuid,
                }
            );

        private static async Task AssertNoMessagesAreReturned(ReleaseVersionPublishedEventDto payload)
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            Assert.Empty(response.RefreshReleaseDocumentMessages);
            Assert.Empty(response.RemoveReleaseDocumentMessages);
            Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
            Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
        }
    }

    public class ReleaseDocumentTests : OnReleaseVersionPublishedFunctionTests
    {
        [Theory]
        [MemberData(nameof(EventsThatRefreshReleaseDocument))]
        public async Task WhenReleaseVersionPublished_ThenReleaseDocumentIsRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            RefreshReleaseDocumentMessageDto[] expected = [new() { PublicationSlug = payload.PublicationSlug }];
            Assert.Equal(expected, response.RefreshReleaseDocumentMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRefreshReleaseDocument))]
        public async Task GivenPublicationIsArchived_WhenReleaseVersionPublished_ThenNoReleaseDocumentIsRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload with { IsPublicationArchived = true });

            // Assert
            Assert.Empty(response.RefreshReleaseDocumentMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatDoNotRefreshReleaseDocument))]
        public async Task WhenReleaseVersionPublished_ThenNoReleaseDocumentIsRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            Assert.Empty(response.RefreshReleaseDocumentMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRemoveReleaseDocument))]
        public async Task WhenReleaseVersionPublished_ThenPreviousReleaseDocumentIsRemoved(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            // The release documents are keyed on the latest Release Id.
            // If the newly published release version is for a different release then the new release
            // document will be created using its new ReleaseId.
            // Therefore, the existing, previously latest release document needs to be removed.
            RemoveReleaseDocumentMessageDto[] expected =
            [
                new() { ReleaseId = payload.PreviousLatestPublishedReleaseId },
            ];
            Assert.Equal(expected, response.RemoveReleaseDocumentMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRemoveReleaseDocument))]
        public async Task GivenPublicationIsArchived_WhenReleaseVersionPublished_ThenNoReleaseDocumentIsRemoved(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload with { IsPublicationArchived = true });

            // Assert
            Assert.Empty(response.RemoveReleaseDocumentMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatDoNotRemoveReleaseDocument))]
        public async Task WhenReleaseVersionPublished_ThenNoReleaseDocumentIsRemoved(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            Assert.Empty(response.RemoveReleaseDocumentMessages);
        }

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatRefreshReleaseDocument =>
            [
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForNewLatestRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsTheFirstRelease,
            ];

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatDoNotRefreshReleaseDocument =>
            [NewReleaseVersionPublishedEvents.NewlyPublishedIsForOlderRelease];

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatRemoveReleaseDocument =>
            [NewReleaseVersionPublishedEvents.NewlyPublishedIsForNewLatestRelease];

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatDoNotRemoveReleaseDocument =>
            [
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsTheFirstRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForOlderRelease,
            ];
    }

    public class DataSetDocumentTests : OnReleaseVersionPublishedFunctionTests
    {
        [Theory]
        [MemberData(nameof(EventsThatRefreshPublicationDataSetDocuments))]
        public async Task WhenReleaseVersionPublished_ThenPublicationDataSetDocumentsAreRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            RefreshPublicationDataSetDocumentsMessageDto[] expected =
            [
                new() { PublicationId = payload.PublicationId, PublicationSlug = payload.PublicationSlug },
            ];
            Assert.Equal(expected, response.RefreshPublicationDataSetDocumentsMessages);
            Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRefreshPublicationDataSetDocuments))]
        public async Task GivenPublicationIsArchived_WhenReleaseVersionPublished_ThenPublicationDataSetDocumentsAreRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Arrange
            var archivedPayload = payload with
            {
                IsPublicationArchived = true,
            };

            // Act
            var response = await PublishEvent(archivedPayload);

            // Assert
            RefreshPublicationDataSetDocumentsMessageDto[] expected =
            [
                new()
                {
                    PublicationId = archivedPayload.PublicationId,
                    PublicationSlug = archivedPayload.PublicationSlug,
                },
            ];
            Assert.Equal(expected, response.RefreshPublicationDataSetDocumentsMessages);
            Assert.Empty(response.RefreshReleaseDataSetDocumentsMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRefreshReleaseDataSetDocuments))]
        public async Task WhenReleaseVersionPublished_ThenReleaseDataSetDocumentsAreRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Act
            var response = await PublishEvent(payload);

            // Assert
            RefreshReleaseDataSetDocumentsMessageDto[] expected =
            [
                new()
                {
                    PublicationId = payload.PublicationId,
                    PublicationSlug = payload.PublicationSlug,
                    ReleaseId = payload.ReleaseId,
                    ReleaseSlug = payload.ReleaseSlug,
                },
            ];
            Assert.Equal(expected, response.RefreshReleaseDataSetDocumentsMessages);
            Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
        }

        [Theory]
        [MemberData(nameof(EventsThatRefreshReleaseDataSetDocuments))]
        public async Task GivenPublicationIsArchived_WhenReleaseVersionPublished_ThenReleaseDataSetDocumentsAreRefreshed(
            ReleaseVersionPublishedEventDto payload
        )
        {
            // Arrange
            var archivedPayload = payload with
            {
                IsPublicationArchived = true,
            };

            // Act
            var response = await PublishEvent(archivedPayload);

            // Assert
            RefreshReleaseDataSetDocumentsMessageDto[] expected =
            [
                new()
                {
                    PublicationId = archivedPayload.PublicationId,
                    PublicationSlug = archivedPayload.PublicationSlug,
                    ReleaseId = archivedPayload.ReleaseId,
                    ReleaseSlug = archivedPayload.ReleaseSlug,
                },
            ];
            Assert.Equal(expected, response.RefreshReleaseDataSetDocumentsMessages);
            Assert.Empty(response.RefreshPublicationDataSetDocumentsMessages);
        }

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatRefreshPublicationDataSetDocuments =>
            [NewReleaseVersionPublishedEvents.NewlyPublishedIsForNewLatestRelease];

        public static TheoryData<ReleaseVersionPublishedEventDto> EventsThatRefreshReleaseDataSetDocuments =>
            [
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForExistingLatestRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsTheFirstRelease,
                NewReleaseVersionPublishedEvents.NewlyPublishedIsForOlderRelease,
                // NewlyPublishedIsForNewLatestRelease is not included because when a different release becomes the latest,
                // the whole publication's data set documents are refreshed instead of only the release's.
            ];
    }

    private static class NewReleaseVersionPublishedEvents
    {
        private const string PublicationSlug = "publication-slug";
        private const string ReleaseSlug = "release-slug";

        public static ReleaseVersionPublishedEventDto NewlyPublishedIsForExistingLatestRelease
        {
            get
            {
                // A new version of the latest release is published, so the latest release is unchanged.
                // ReleaseId, LatestPublishedReleaseId and PreviousLatestPublishedReleaseId all refer to the same release.
                var releaseId = Guid.NewGuid();
                return new ReleaseVersionPublishedEventDto
                {
                    ReleaseVersionId = Guid.NewGuid(),
                    ReleaseId = releaseId,
                    ReleaseSlug = ReleaseSlug,
                    PublicationId = Guid.NewGuid(),
                    PublicationSlug = PublicationSlug,
                    LatestPublishedReleaseId = releaseId,
                    PreviousLatestPublishedReleaseId = releaseId,
                    IsPublicationArchived = false,
                };
            }
        }

        public static ReleaseVersionPublishedEventDto NewlyPublishedIsForNewLatestRelease
        {
            get
            {
                // A different release becomes the new latest, replacing the previous latest release.
                // ReleaseId and LatestPublishedReleaseId refer to the same release,
                // but a different release to PreviousLatestPublishedReleaseId.
                var releaseId = Guid.NewGuid();
                return new ReleaseVersionPublishedEventDto
                {
                    ReleaseVersionId = Guid.NewGuid(),
                    ReleaseId = releaseId,
                    ReleaseSlug = ReleaseSlug,
                    PublicationId = Guid.NewGuid(),
                    PublicationSlug = PublicationSlug,
                    LatestPublishedReleaseId = releaseId,
                    PreviousLatestPublishedReleaseId = Guid.NewGuid(),
                    IsPublicationArchived = false,
                };
            }
        }

        public static ReleaseVersionPublishedEventDto NewlyPublishedIsTheFirstRelease
        {
            get
            {
                // The first release in the publication is published, so there's no previous latest release.
                // ReleaseId and LatestPublishedReleaseId refer to the same release,
                // but PreviousLatestPublishedReleaseId is null.
                var releaseId = Guid.NewGuid();
                return new ReleaseVersionPublishedEventDto
                {
                    ReleaseVersionId = Guid.NewGuid(),
                    ReleaseId = releaseId,
                    ReleaseSlug = ReleaseSlug,
                    PublicationId = Guid.NewGuid(),
                    PublicationSlug = PublicationSlug,
                    LatestPublishedReleaseId = releaseId,
                    PreviousLatestPublishedReleaseId = null,
                    IsPublicationArchived = false,
                };
            }
        }

        public static ReleaseVersionPublishedEventDto NewlyPublishedIsForOlderRelease
        {
            get
            {
                // A new version (possibly the first) of an older release in the series is published,
                // so the latest release is unchanged.
                // LatestPublishedReleaseId and PreviousLatestPublishedReleaseId refer to the same release,
                // but a different release to ReleaseId.
                var latestReleaseId = Guid.NewGuid();
                return new ReleaseVersionPublishedEventDto
                {
                    ReleaseVersionId = Guid.NewGuid(),
                    ReleaseId = Guid.NewGuid(),
                    ReleaseSlug = ReleaseSlug,
                    PublicationId = Guid.NewGuid(),
                    PublicationSlug = PublicationSlug,
                    LatestPublishedReleaseId = latestReleaseId,
                    PreviousLatestPublishedReleaseId = latestReleaseId,
                    IsPublicationArchived = false,
                };
            }
        }
    }
}
