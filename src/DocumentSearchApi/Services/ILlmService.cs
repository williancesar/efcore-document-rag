namespace DocumentSearchApi.Services;

public interface ILlmService
{
    Task<string> GenerateResponseAsync(
        string query,
        IEnumerable<string> contextDocuments,
        CancellationToken cancellationToken = default);
}
