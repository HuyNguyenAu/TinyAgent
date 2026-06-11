namespace TinyAgent.Tests.Utils;

public class DateTimeProviderTests
{
    [Fact]
    public void GetTimestamp_When_Called_Should_Return_Formatted_String()
    {
        // Arrange.
        DateTimeProvider provider = new();
        DateTime before = DateTime.Now;

        // Act.
        string timestamp = provider.GetTimestamp();

        // Assert.
        DateTime after = DateTime.Now;

        try
        {
            DateTime parsed = DateTime.ParseExact(timestamp, "yyyy-MM-ddTHH-mm-ss", null);
            Assert.InRange(parsed, before.AddSeconds(-1), after.AddSeconds(1));
        }
        catch (FormatException ex)
        {
            Assert.Fail($"Failed to parse timestamp. Format may be incorrect. Exception: {ex}");
        }
    }
}

