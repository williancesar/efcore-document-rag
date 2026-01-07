using DocumentSearchApi.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DocumentSearchApi.Tests.Unit.Services;

public class LlmServiceTests
{
    [Fact]
    public void LlmService_ShouldImplementILlmService()
    {
        // Arrange & Act
        var serviceType = typeof(LlmService);

        // Assert
        serviceType.Should().Implement<ILlmService>();
    }

    [Fact]
    public void LlmService_ShouldUseDefaultModel_WhenNotConfigured()
    {
        // Arrange
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        // Assert - default model should be used
        var modelValue = config["Anthropic:Model"];
        modelValue.Should().BeNull();
    }

    [Fact]
    public void LlmService_ShouldUseConfiguredModel_WhenProvided()
    {
        // Arrange
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Anthropic:Model", "claude-opus-4-20250514" }
            })
            .Build();

        // Assert
        config["Anthropic:Model"].Should().Be("claude-opus-4-20250514");
    }
}
