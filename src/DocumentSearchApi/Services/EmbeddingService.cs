using OpenAI.Embeddings;

namespace DocumentSearchApi.Services;

public class EmbeddingService(EmbeddingClient client, ILogger<EmbeddingService> logger) : IEmbeddingService
{
    public async Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Generating embedding for text of length {Length}", text.Length);

        var response = await client.GenerateEmbeddingAsync(text, cancellationToken: cancellationToken);

        return response.Value.ToFloats();
    }
}
