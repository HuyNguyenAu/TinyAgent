using AutoFixture;
using Moq;
using TinyAgent.Core;
using Xunit;

namespace TinyAgent.Tests;

public class HandlerTests
{
    private readonly Fixture _fixture = new();

    [Fact]
    public async Task Handler_OnIdleAsync_Should_Return_InputReceivedMessage()
    {
        // Arrange.
        string expectedInput = _fixture.Create<string>();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.GetUserInputAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expectedInput);

        Mock<IOpenAIProvider> openAIProviderMock = new();

        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act.
        IMessage[] messages = await handler.OnIdleAsync(cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<InputReceivedMessage>(message);
        Assert.Equal(expectedInput, ((InputReceivedMessage)message).Content);
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_IsCommand_Should_Throw_NotImplementedException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(true);

        InputReceivedMessage inputReceivedMessage = new(Content: $"/{_fixture.Create<string>()}");
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<NotImplementedException>(async () => await handler.OnParseInputAsync(inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync());
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_NotCommand_Should_Return_PromptReceivedMessage()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(false);

        InputReceivedMessage inputReceivedMessage = new(Content: _fixture.Create<string>());
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act.
        IMessage[] messages = await handler.OnParseInputAsync(inputReceivedMessage, cancellationTokenSource.Token).ToArrayAsync();

        // Assert.
        Assert.Single(messages);

        IMessage message = messages[0];

        Assert.IsType<PromptReceivedMessage>(message);
        Assert.Equal(inputReceivedMessage.Content, ((PromptReceivedMessage)message).Content);
    }

    [Fact]
    public async Task Handler_OnParseInputAsync_NotInputReceivedMessage_Should_Throw_ArgumentException()
    {
        // Arrange.
        Mock<IOpenAIProvider> openAIProviderMock = new();

        Mock<IInputProvider> inputProviderMock = new();
        inputProviderMock.Setup(provider => provider.TryParseCommand(It.IsAny<string>(), out It.Ref<Command?>.IsAny)).Returns(true);

        EmptyMessage emptyMessage = new();
        CancellationTokenSource cancellationTokenSource = new();
        Handler handler = new(inputProviderMock.Object, openAIProviderMock.Object);

        // Act & Assert.
        await Assert.ThrowsAsync<ArgumentException>(async () => await handler.OnParseInputAsync(emptyMessage, cancellationTokenSource.Token).ToArrayAsync());
    }
}
