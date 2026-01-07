using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace DocumentSearchApi.Services;

public class TextExtractionService(ILogger<TextExtractionService> logger) : ITextExtractionService
{
    private static readonly string[] _supportedExtensions = [".pdf", ".docx", ".doc", ".txt", ".md"];

    public IReadOnlyList<string> SupportedExtensions => _supportedExtensions;

    public bool IsSupported(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return _supportedExtensions.Contains(extension);
    }

    public async Task<string> ExtractTextAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        logger.LogInformation("Extracting text from file: {FileName} (type: {Extension})", fileName, extension);

        return extension switch
        {
            ".pdf" => await ExtractFromPdfAsync(fileStream, cancellationToken),
            ".docx" => await ExtractFromDocxAsync(fileStream, cancellationToken),
            ".doc" => throw new NotSupportedException("Legacy .doc format is not supported. Please convert to .docx"),
            ".txt" or ".md" => await ExtractFromTextFileAsync(fileStream, cancellationToken),
            _ => throw new NotSupportedException($"File type '{extension}' is not supported")
        };
    }

    private async Task<string> ExtractFromPdfAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        await fileStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        using var document = PdfDocument.Open(memoryStream);
        var textBuilder = new StringBuilder();

        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();
            textBuilder.AppendLine(page.Text);
        }

        var text = textBuilder.ToString().Trim();
        logger.LogDebug("Extracted {CharCount} characters from PDF", text.Length);

        return text;
    }

    private async Task<string> ExtractFromDocxAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        await fileStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        using var document = WordprocessingDocument.Open(memoryStream, false);
        var body = document.MainDocumentPart?.Document.Body;

        if (body == null)
        {
            return string.Empty;
        }

        var textBuilder = new StringBuilder();

        foreach (var paragraph in body.Elements<Paragraph>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            textBuilder.AppendLine(paragraph.InnerText);
        }

        var text = textBuilder.ToString().Trim();
        logger.LogDebug("Extracted {CharCount} characters from DOCX", text.Length);

        return text;
    }

    private async Task<string> ExtractFromTextFileAsync(Stream fileStream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = await reader.ReadToEndAsync(cancellationToken);

        logger.LogDebug("Read {CharCount} characters from text file", text.Length);

        return text.Trim();
    }
}
