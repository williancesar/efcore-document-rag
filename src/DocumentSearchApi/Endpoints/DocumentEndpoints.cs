using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;
using DocumentSearchApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace DocumentSearchApi.Endpoints;

public static class DocumentEndpoints
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    public static RouteGroupBuilder MapDocumentEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/upload", UploadDocument)
            .WithName("UploadDocument")
            .WithSummary("Upload a new document to the knowledge base")
            .WithDescription("Uploads a document (PDF, DOCX, TXT, MD), extracts text, generates embeddings using OpenAI, and stores it in the database")
            .Accepts<DocumentUploadRequest>("multipart/form-data")
            .Produces<DocumentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .DisableAntiforgery();

        group.MapGet("/", GetAllDocuments)
            .WithName("GetAllDocuments")
            .WithSummary("List all documents in the knowledge base")
            .WithDescription("Returns all documents stored in the database, ordered by creation date")
            .Produces<IReadOnlyList<DocumentResponse>>();

        group.MapGet("/supported-formats", GetSupportedFormats)
            .WithName("GetSupportedFormats")
            .WithSummary("List supported file formats for upload")
            .Produces<IReadOnlyList<string>>();

        return group;
    }

    private static async Task<Results<Created<DocumentResponse>, ValidationProblem>> UploadDocument(
        [FromForm] DocumentUploadRequest request,
        IDocumentService documentService,
        ITextExtractionService textExtractionService,
        CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length == 0)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                { "File", ["A file is required"] }
            });
        }

        if (request.File.Length > MaxFileSizeBytes)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                { "File", [$"File size exceeds the maximum allowed size of {MaxFileSizeBytes / 1024 / 1024} MB"] }
            });
        }

        if (!textExtractionService.IsSupported(request.File.FileName))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                { "File", [$"File type not supported. Supported formats: {string.Join(", ", textExtractionService.SupportedExtensions)}"] }
            });
        }

        var result = await documentService.UploadDocumentAsync(request, cancellationToken);

        return TypedResults.Created($"/documents/{result.Id}", result);
    }

    private static async Task<Ok<IReadOnlyList<DocumentResponse>>> GetAllDocuments(
        IDocumentService documentService,
        CancellationToken cancellationToken)
    {
        var documents = await documentService.GetAllDocumentsAsync(cancellationToken);
        return TypedResults.Ok(documents);
    }

    private static Ok<IReadOnlyList<string>> GetSupportedFormats(ITextExtractionService textExtractionService)
    {
        return TypedResults.Ok(textExtractionService.SupportedExtensions);
    }
}
