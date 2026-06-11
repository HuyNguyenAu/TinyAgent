namespace TinyAgent.Tests.AgentExecution;

public class ParseHandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task HandleAsync_When_InputIsCommand_Should_Return_CommandRequested()
    {
        // Arrange.
        string input = "/quit";
        string? commandName = "quit";
        UserInputReceived incomingMessage = new(input);


        Mock<ICommandParser> commandParserMock = new();
        commandParserMock.Setup(service => service.TryParseCommand(input, out commandName)).Returns(true);

        ParseHandler handler = new(commandParserMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(incomingMessage, cancellationToken);

        // Assert.
        CommandRequested commandMessage = Assert.IsType<CommandRequested>(result);
        Assert.Equal(commandName, commandMessage.Name);
    }

    [Fact]
    public async Task HandleAsync_When_InputIsNotCommand_Should_Return_PromptRequested()
    {
        // Arrange.
        string input = "hello";
        string? commandName;
        UserInputReceived incomingMessage = new(input);

        Mock<ICommandParser> commandParserMock = new();
        commandParserMock.Setup(service => service.TryParseCommand(input, out commandName)).Returns(false);

        ParseHandler handler = new(commandParserMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act.
        IMessage result = await handler.HandleAsync(incomingMessage, cancellationToken);

        // Assert.
        PromptRequested promptMessage = Assert.IsType<PromptRequested>(result);
        Assert.Equal(input, promptMessage.Content);
    }

    [Fact]
    public async Task HandleAsync_When_NotUserInputReceived_Should_Return_ErrorOccurred()
    {
        // Arrange.
        Mock<ICommandParser> commandParserMock = new();

        ParseHandler handler = new(commandParserMock.Object);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // Act
        IMessage result = await handler.HandleAsync(new Initial(), cancellationToken);
        
        // Assert.
        Assert.IsType<ErrorOccurred>(result);
        var errorOccurred = (ErrorOccurred)result;
        Assert.False(errorOccurred.IsRecoverable);
    }
}

