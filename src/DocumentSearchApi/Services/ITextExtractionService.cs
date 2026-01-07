namespace DocumentSearchApi.Services;

public interface ITextExtractionService
{
    Task<string> ExtractTextAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default);
    bool IsSupported(string fileName);
    IReadOnlyList<string> SupportedExtensions { get; }
}
