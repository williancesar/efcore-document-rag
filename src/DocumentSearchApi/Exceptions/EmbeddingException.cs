namespace DocumentSearchApi.Exceptions;

/// <summary>
/// Exception thrown when embedding generation fails.
/// </summary>
public class EmbeddingException : Exception
{
    public EmbeddingException(string message)
        : base(message)
    {
    }

    public EmbeddingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
