namespace DocumentSearchApi.Exceptions;

/// <summary>
/// Exception thrown when the LLM service fails to generate a response.
/// </summary>
public class LlmException : Exception
{
    public LlmException(string message)
        : base(message)
    {
    }

    public LlmException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
