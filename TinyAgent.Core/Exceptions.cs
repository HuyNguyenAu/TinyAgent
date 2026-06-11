
namespace TinyAgent.Core;

#region Tool Loader

public sealed class LoadToolException(string message, Exception? innerException = null) : Exception(message, innerException);

#endregion

