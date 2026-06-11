namespace TinyAgent.Tests.ToolManagement;

public class ReloadToolsToolTests
{
    [Fact]
    public async Task ExecuteAsync_When_Called_Should_ReturnRequestReloadTrue()
    {
        // Arrange.
        Mock<IToolHelpers> toolHelpersMock = new();
        toolHelpersMock.Setup(helper => helper.TryDeserializeArguments(It.IsAny<string>(), out It.Ref<ReloadToolsTool.ReloadToolsArguments?>.IsAny, out It.Ref<string?>.IsAny))
            .Returns((string arguments, out ReloadToolsTool.ReloadToolsArguments? deserializedArgs, out string? errorMessage) =>
            {
                deserializedArgs = new ReloadToolsTool.ReloadToolsArguments();
                errorMessage = null;
                return true;
            });

        ITool tool = new ReloadToolsTool(toolHelpersMock.Object);

        // Act.
        ToolResult result = await tool.ExecuteAsync("{}", TestContext.Current.CancellationToken);

        // Assert.
        Assert.True(result.Success);
        Assert.True(result.RequestReload);
        Assert.Equal("Reloading tools...", result.Result);
    }
}

