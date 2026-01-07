namespace DocumentSearchApi.Exceptions;

/// <summary>
/// Exception thrown when a potential prompt injection attack is detected.
/// </summary>
public class PromptInjectionException : Exception
{
    public PromptInjectionException()
        : base("Potential prompt injection detected in user input.")
    {
    }

    public PromptInjectionException(string message)
        : base(message)
    {
    }

    public PromptInjectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
