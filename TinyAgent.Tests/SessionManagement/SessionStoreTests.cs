using Microsoft.Extensions.Options;

namespace TinyAgent.Tests.SessionManagement;

public class SessionStoreTests : IDisposable
{
    private readonly Fixture _fixture = new();
    private readonly string _dataDirectory = Path.Combine(TestHelpers.GetSourceDirectory(), "..", "data", Guid.NewGuid().ToString());

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (Directory.Exists(_dataDirectory))
        {
            Directory.Delete(_dataDirectory, true);
        }
    }

    [Fact]
    public void Constructor_When_Called_Should_Create_Log_File_With_Timestamp()
    {
        // Arrange.
        string dateTimestamp = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(dateTimestamp);

        // Act.
        using SessionStore store = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Assert.
        string expectedFilePath = Path.Combine(_dataDirectory, $"session-{dateTimestamp}.jsonl");
        Assert.True(File.Exists(expectedFilePath));
    }

    [Fact]
    public void OnMessage_When_PromptRequested_Is_Received_Should_Add_UserHistoryEntry()
    {
        // Arrange.
        string promptContent = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(_fixture.Create<string>());

        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Act.
        sessionStore.OnMessage(new PromptRequested(promptContent));

        // Assert.
        SessionEntry entry = Assert.Single(sessionStore.GetEntries());

        Assert.Equal(SessionEntryRole.User, entry.Role);
        Assert.Equal(promptContent, entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnMessage_When_GenerationCompleted_Is_Received_Should_Add_AssistantHistoryEntry()
    {
        // Arrange.
        string content = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(_fixture.Create<string>());

        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Act.
        sessionStore.OnMessage(new GenerationCompleted(content));

        // Assert.
        SessionEntry entry = Assert.Single(sessionStore.GetEntries());

        Assert.Equal(SessionEntryRole.Assistant, entry.Role);
        Assert.Equal(content, entry.Content);
        Assert.Null(entry.ToolName);
        Assert.Null(entry.ToolArguments);
    }

    [Fact]
    public void OnMessage_When_ToolExecutionRequested_And_Result_And_Error_Are_Received_Should_Add_ToolRequest_ToolResult_And_ToolErrorEntries()
    {
        // Arrange.
        string toolId = _fixture.Create<string>();
        string toolName = _fixture.Create<string>();
        string toolArguments = _fixture.Create<string>();
        string toolResult = _fixture.Create<string>();
        string toolError = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(_fixture.Create<string>());

        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Act.
        sessionStore.OnMessage(new ToolExecutionRequested(toolId, toolName, toolArguments, string.Empty));
        sessionStore.OnMessage(new ToolExecutionCompleted(toolId, toolName, toolResult));
        sessionStore.OnMessage(new ToolExecutionFailed(toolId, toolName, toolError));

        // Assert.
        SessionEntry[] history = [.. sessionStore.GetEntries()];
        Assert.Equal(3, history.Length);

        SessionEntry requestEntry = history[0];
        Assert.Equal(SessionEntryRole.ToolCall, requestEntry.Role);
        Assert.Equal(toolArguments, requestEntry.ToolArguments);
        Assert.Equal(toolId, requestEntry.ToolId);
        Assert.Equal(toolName, requestEntry.ToolName);
        Assert.Equal(toolArguments, requestEntry.ToolArguments);

        SessionEntry resultEntry = history[1];
        Assert.Equal(SessionEntryRole.ToolResult, resultEntry.Role);
        Assert.Equal(toolResult, resultEntry.Content);
        Assert.Equal(toolId, resultEntry.ToolId);

        SessionEntry errorEntry = history[2];
        Assert.Equal(SessionEntryRole.ToolError, errorEntry.Role);
        Assert.Equal(toolError, errorEntry.Content);
        Assert.Equal(toolId, errorEntry.ToolId);
    }

    [Fact]
    public void OnMessage_When_RetryRequested_And_ErrorOccurred_Are_Received_Should_Add_ToolErrorEntries()
    {
        // Arrange.
        string retryReason = _fixture.Create<string>();
        string errorReason = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(_fixture.Create<string>());

        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Act.
        sessionStore.OnMessage(new RetryRequested("toolId", retryReason));
        sessionStore.OnMessage(new ErrorOccurred(errorReason, false));

        // Assert.
        SessionEntry[] history = [.. sessionStore.GetEntries()];
        Assert.Equal(2, history.Length);

        Assert.Equal(SessionEntryRole.ToolError, history[0].Role);
        Assert.Equal(retryReason, history[0].Content);

        Assert.Equal(SessionEntryRole.ToolError, history[1].Role);
        Assert.Equal(errorReason, history[1].Content);
    }

    [Fact]
    public void OnMessage_When_SessionClearRequested_Is_Received_Should_Clear_History_And_Start_New_Log_File()
    {
        // Arrange.
        string firstTimestamp = "2023-01-01-120000";
        string secondTimestamp = "2023-01-01-120001";

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.SetupSequence(provider => provider.GetTimestamp())
            .Returns(firstTimestamp)
            .Returns(secondTimestamp);

        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);
        sessionStore.OnMessage(new PromptRequested(_fixture.Create<string>()));

        // Act.
        sessionStore.OnMessage(new SessionClearRequested());

        // Assert.
        Assert.Empty(sessionStore.GetEntries());

        string firstFilePath = Path.Combine(_dataDirectory, $"session-{firstTimestamp}.jsonl");
        string secondFilePath = Path.Combine(_dataDirectory, $"session-{secondTimestamp}.jsonl");

        Assert.True(File.Exists(firstFilePath));
        Assert.True(File.Exists(secondFilePath));
    }

    [Fact]
    public void OnMessage_When_MessagesAreReceived_Should_Write_To_Disk()
    {
        // Arrange.
        string dateTimestamp = _fixture.Create<string>();

        Mock<IOptions<SessionOptions>> optionsMock = new();
        optionsMock.Setup(options => options.Value).Returns(new SessionOptions { Directory = _dataDirectory });

        Mock<IDateTimeProvider> dateTimeProviderMock = new();
        dateTimeProviderMock.Setup(provider => provider.GetTimestamp()).Returns(dateTimestamp);

        string expectedFilePath = Path.Combine(_dataDirectory, $"session-{dateTimestamp}.jsonl");
        using SessionStore sessionStore = new(optionsMock.Object, dateTimeProviderMock.Object);

        // Act.
        sessionStore.OnMessage(new PromptRequested("hello"));
        sessionStore.OnMessage(new GenerationCompleted("hi"));


        // Assert.
        sessionStore.Dispose();

        Assert.True(File.Exists(expectedFilePath));
        string[] lines = File.ReadAllLines(expectedFilePath);
        Assert.Equal(2, lines.Length);
        Assert.Contains("\"Role\":\"User\"", lines[0]);
        Assert.Contains("\"Content\":\"hello\"", lines[0]);
        Assert.Contains("\"Role\":\"Assistant\"", lines[1]);
        Assert.Contains("\"Content\":\"hi\"", lines[1]);
    }
}


