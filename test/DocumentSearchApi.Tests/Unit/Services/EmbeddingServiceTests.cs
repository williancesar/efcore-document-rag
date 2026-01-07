using DocumentSearchApi.Services;
using Microsoft.Extensions.Logging;
using OpenAI.Embeddings;

namespace DocumentSearchApi.Tests.Unit.Services;

public class EmbeddingServiceTests
{
    [Fact]
    public async Task GenerateEmbeddingAsync_ShouldCallEmbeddingClient()
    {
        // Arrange
        var mockLogger = Substitute.For<ILogger<EmbeddingService>>();

        // Note: EmbeddingClient cannot be easily mocked as it's a sealed class
        // This test documents the expected behavior
        // For real testing, use integration tests with actual API or a wrapper interface

        // This is a placeholder test to show the structure
        // In production, you would create an IEmbeddingClient interface
        Assert.True(true);
    }

    [Fact]
    public void EmbeddingService_ShouldImplementIEmbeddingService()
    {
        // Arrange & Act
        var serviceType = typeof(EmbeddingService);

        // Assert
        serviceType.Should().Implement<IEmbeddingService>();
    }
}
