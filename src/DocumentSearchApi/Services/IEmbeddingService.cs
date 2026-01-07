namespace DocumentSearchApi.Services;

/// <summary>
/// Service for generating text embeddings using OpenAI's embedding models.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Generates a vector embedding for the provided text using OpenAI's embedding model.
    /// </summary>
    /// <param name="text">The text to generate an embedding for.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A 1536-dimensional embedding vector.</returns>
    /// <exception cref="Exceptions.EmbeddingException">Thrown when embedding generation fails.</exception>
    Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default);
}
