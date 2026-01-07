namespace DocumentSearchApi.Services;

/// <summary>
/// Service for extracting text content from various document formats.
/// </summary>
public interface ITextExtractionService
{
    /// <summary>
    /// Extracts text content from a file stream based on the file extension.
    /// </summary>
    /// <param name="fileStream">The stream containing the file content.</param>
    /// <param name="fileName">The name of the file (used to determine format).</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The extracted text content.</returns>
    /// <exception cref="NotSupportedException">Thrown when the file format is not supported.</exception>
    Task<string> ExtractTextAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the file format is supported for text extraction.
    /// </summary>
    /// <param name="fileName">The name of the file to check.</param>
    /// <returns>True if the file format is supported; otherwise, false.</returns>
    bool IsSupported(string fileName);

    /// <summary>
    /// Gets the list of supported file extensions.
    /// </summary>
    IReadOnlyList<string> SupportedExtensions { get; }
}
