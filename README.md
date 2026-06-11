# TinyAgent

TinyAgent is a simple, state driven AI agent built with .NET. It uses a state machine to manage agent execution and provides a set of built in tools for interacting with the file system and executing commands.

## Features

- **State-Based Agent Logic**: Managed transitions between Idle, Parse, Generate, and Tool Execution states.
- **Built-in Tools**: A collection of tools for common tasks:
    - `ExecuteCommandTool`: Executes shell commands.
    - `FindTool`: Searches for files based on patterns.
    - `ListTool`: Lists files and directories.
    - `ReadFileTool`: Reads the contents of a file.
    - `WriteFileTool`: Writes or overwrites a file.
    - `ReplaceTool`: Performs surgical text replacements in files.
    - `ReloadToolsTool`: Dynamically reloads tools from the tool catalog.
- **Extensible Toolset**: Easily add new tools.
- **OpenAI Integration**: Designed to work with OpenAI compatible providers for text generation.

## Getting Started
Clone the repository and navigate to the `TinyAgent.Core` project to run the agent.

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later.

### Running the Application

To start the agent:

```bash
cd TinyAgent.Core
dotnet run
```

### Running Tests

The project includes a comprehensive suite of unit tests. To run them:

```bash
dotnet test
```

## Project Structure

- `TinyAgent.Core`: The core logic, including agent execution, tool management, and messaging.
- `TinyAgent.Tests`: Unit tests for the core components.
