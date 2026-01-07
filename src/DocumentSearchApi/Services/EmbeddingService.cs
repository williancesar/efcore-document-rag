using DocumentSearchApi.Exceptions;
using OpenAI.Embeddings;
using Polly;
using Polly.Retry;

namespace DocumentSearchApi.Services;

/// <summary>
/// Service for generating text embeddings using OpenAI's embedding models.
/// </summary>
public class EmbeddingService(EmbeddingClient client, ILogger<EmbeddingService> logger) : IEmbeddingService
{
    private readonly AsyncRetryPolicy _retryPolicy = Policy
        .Handle<HttpRequestException>()
        .Or<TaskCanceledException>()
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            onRetry: (exception, timeSpan, retryCount, context) =>
            {
                // Logging handled via context if needed
            });

    /// <inheritdoc />
    public async Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Generating embedding for text of length {Length}", text.Length);

        try
        {
            var response = await _retryPolicy.ExecuteAsync(async () =>
                await client.GenerateEmbeddingAsync(text, cancellationToken: cancellationToken));

            return response.Value.ToFloats();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to generate embedding after retries");
            throw new EmbeddingException("Failed to generate embedding from OpenAI service.", ex);
        }
    }
}
