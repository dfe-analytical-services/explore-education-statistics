using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Extensions;
using GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Builders;

namespace GovUk.Education.ExploreEducationStatistics.Content.Search.FunctionApp.Tests.Extensions;

public abstract class EventGridEventExtensionsTests
{
    public class GetSubjectAsGuidTests : EventGridEventExtensionsTests
    {
        [Fact]
        public void WhenSubjectIsAGuid_ReturnsGuid()
        {
            var id = Guid.NewGuid();
            var eventGridEvent = new EventGridEventBuilder().WithSubject(id.ToString()).Build();

            Assert.Equal(id, eventGridEvent.GetSubjectAsGuid());
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-guid")]
        [InlineData("publication-slug")]
        public void WhenSubjectIsNotAGuid_ThrowsFormatException(string subject)
        {
            var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).Build();

            var exception = Assert.Throws<FormatException>(() => eventGridEvent.GetSubjectAsGuid());
            Assert.Contains($"Subject \"{subject}\"", exception.Message);
        }
    }

    public class GetSubjectAsGuidOrNullTests : EventGridEventExtensionsTests
    {
        [Fact]
        public void WhenSubjectIsAGuid_ReturnsGuid()
        {
            var id = Guid.NewGuid();
            var eventGridEvent = new EventGridEventBuilder().WithSubject(id.ToString()).Build();

            Assert.Equal(id, eventGridEvent.GetSubjectAsGuidOrNull());
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-guid")]
        [InlineData("publication-slug")]
        public void WhenSubjectIsNotAGuid_ReturnsNull(string subject)
        {
            var eventGridEvent = new EventGridEventBuilder().WithSubject(subject).Build();

            Assert.Null(eventGridEvent.GetSubjectAsGuidOrNull());
        }
    }
}
