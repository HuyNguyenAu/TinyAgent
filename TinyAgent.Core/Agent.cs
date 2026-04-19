namespace TinyAgent.Core;

public enum State
{
    /// <summary>
    /// Initial state; system is waiting for user interaction. 
    /// </summary>
    Idle,
    /// <summary>
    /// Analyzing the user input to determine the execution path.
    /// </summary>
    ParseInput,
    /// <summary>
    /// Executing a direct CLI tool.
    /// </summary>
    ExecuteCommand,
    /// <summary>
    /// The LLM Inference Engine is generating a response.
    /// </summary>
    Generate,
    /// <summary>
    /// Pausing generation to call an external extension or tool.
    /// </summary>
    InvokeExtension,
    /// <summary>
    /// Managing failures using simple or extended retry logic.
    /// </summary>
    HandleError,
    /// <summary>
    /// Releasing resources and preparing for the next request.
    /// </summary>
    CleanUp,
    /// <summary>
    /// Terminal state reached after a critical, unrecoverable failure.
    /// </summary>
    Panic
}

public enum Trigger
{
    /// <summary>
    /// Input has been received from the user.
    /// </summary>
    Input,
    /// <summary>
    /// Input analysis confirms the request is a CLI command to be executed directly.
    /// </summary>
    IsCliCommand,
    /// <summary>
    /// Input analysis confirms the request is a prompt for the generator.
    /// </summary>
    IsPrompt,
    /// <summary>
    /// The generator requires external data or a tool execution.
    /// </summary>
    ExtensionCall,
    /// <summary>
    /// The external extension has returned its result to the generator.
    /// </summary>
    ExtensionResult,
    /// <summary>
    /// The inference process is complete and the final output is ready.
    /// </summary>
    FinalOutput,
    /// <summary>
    /// The active process completed successfully.
    /// </summary>
    Success,
    /// <summary>
    /// A non-terminal error was encountered during processing.
    /// </summary>
    Fail,
    /// <summary>
    /// User or system instruction to attempt the operation again after a failure.
    /// </summary>
    Retry,
    /// <summary>
    /// Instruction to stop processing and move to cleanup after a failure.
    /// </summary>
    Abort,
    /// <summary>
    /// Standard reset signal to return the system to the Idle state.
    /// </summary>
    Reset,
    /// <summary>
    /// An unrecoverable error has occurred that requires manual intervention.
    /// </summary>
    Critical
}

public sealed class TransitionException(State currentState, Trigger trigger) : Exception($"Invalid trigger {trigger} in state {currentState}");

public sealed class TriggerException : Exception
{
    public TriggerException(State currentState, Trigger trigger) : base($"Trigger {trigger} did not cause a state transition from {currentState}")
    {
    }

    public TriggerException(State currentState, Trigger trigger, Exception innerException) : base($"Failed to process trigger {trigger} in state {currentState}", innerException)
    {
    }
}

public interface IState
{
    public State Identity { get; }

    IState Transition(Trigger trigger);
}

public class IdleState : IState
{
    public State Identity => State.Idle;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.Input)
        {
            return new ParseInputState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class ParseInputState : IState
{
    public State Identity => State.ParseInput;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.IsCliCommand)
        {
            return new ExecuteCommandState();
        }
        else if (trigger == Trigger.IsPrompt)
        {
            return new GenerateState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class ExecuteCommandState : IState
{
    public State Identity => State.ExecuteCommand;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.Success)
        {
            return new CleanUpState();
        }
        else if (trigger == Trigger.Fail)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class GenerateState : IState
{
    public State Identity => State.Generate;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.ExtensionCall)
        {
            return new InvokeExtensionState();
        }
        else if (trigger == Trigger.FinalOutput)
        {
            return new CleanUpState();
        }
        else if (trigger == Trigger.Fail)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class InvokeExtensionState : IState
{
    public State Identity => State.InvokeExtension;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.ExtensionResult)
        {
            return new GenerateState();
        }
        else if (trigger == Trigger.Fail)
        {
            return new HandleErrorState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class HandleErrorState : IState
{
    public State Identity => State.HandleError;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.Retry)
        {
            return new GenerateState();
        }
        else if (trigger == Trigger.Abort)
        {
            return new CleanUpState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class CleanUpState : IState
{
    public State Identity => State.CleanUp;

    public IState Transition(Trigger trigger)
    {
        if (trigger == Trigger.Reset)
        {
            return new IdleState();
        }
        else if (trigger == Trigger.Critical)
        {
            return new PanicState();
        }

        throw new TransitionException(Identity, trigger);
    }
}

public class PanicState : IState
{
    public State Identity => State.Panic;

    public IState Transition(Trigger trigger)
    {
        return this; // Terminal state, no transitions allowed.
    }
}

public interface IAgent
{
    public void Trigger(Trigger trigger);
}

internal sealed class Agent : IAgent
{
    public IState CurrentState { get; private set; } = new IdleState();

    public void Trigger(Trigger trigger)
    {
        IState nextState;

        try
        {
            nextState = CurrentState.Transition(trigger);
        }
        catch (TransitionException)
        {
            throw;
        }
        catch (Exception e)
        {
            throw new TriggerException(CurrentState.Identity, trigger, e);
        }

        if (nextState == CurrentState)
        {
            throw new TriggerException(CurrentState.Identity, trigger);
        }

        CurrentState = nextState;
    }
}
