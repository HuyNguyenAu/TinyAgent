namespace TinyAgent.Core.Utils;

public interface IDateTimeProvider
{
    string GetTimestamp();
}

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public string GetTimestamp()
    {
        return DateTime.Now.ToString("yyyy-MM-ddTHH-mm-ss");
    }
}

