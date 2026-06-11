namespace TinyAgent.Core.AgentExecution;

public enum AgentState
{
    Idle,
    Parse,
    Generate,
    InvokeTool,
    ExecuteCommand,
    HandleError,
    Panic,
    Terminated
}
