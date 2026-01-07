namespace DocumentSearchApi.Services;

/// <summary>
/// Service for generating LLM responses using Claude with security guardrails.
/// </summary>
public interface ILlmService
{
    /// <summary>
    /// Generates a response from the LLM based on the query and context documents.
    /// Includes prompt injection detection and context size validation.
    /// </summary>
    /// <param name="query">The user's question.</param>
    /// <param name="contextDocuments">The relevant documents to use as context.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The LLM-generated response text.</returns>
    /// <exception cref="Exceptions.LlmException">Thrown when the LLM fails to generate a response.</exception>
    Task<string> GenerateResponseAsync(
        string query,
        IEnumerable<string> contextDocuments,
        CancellationToken cancellationToken = default);
}
