namespace TinyAgent.Core;

public interface IMessage
{
    public string Type { get; }
}

public abstract record Message : IMessage
{
    public string Type => GetType().Name;
}