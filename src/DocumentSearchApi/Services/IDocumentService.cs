using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;

namespace DocumentSearchApi.Services;

/// <summary>
/// Service for document management and hybrid search operations.
/// </summary>
public interface IDocumentService
{
    /// <summary>
    /// Uploads a document, extracts text, generates embeddings, and stores it in the database.
    /// </summary>
    /// <param name="request">The document upload request containing the file and optional title.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The created document response.</returns>
    /// <exception cref="Exceptions.TextExtractionException">Thrown when text extraction fails.</exception>
    /// <exception cref="Exceptions.EmbeddingException">Thrown when embedding generation fails.</exception>
    Task<DocumentResponse> UploadDocumentAsync(
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all documents from the database, ordered by creation date descending.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A list of all documents.</returns>
    Task<IReadOnlyList<DocumentResponse>> GetAllDocumentsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs a hybrid search using weighted Reciprocal Rank Fusion combining
    /// vector (semantic) search and full-text (lexical) search, then generates
    /// an LLM response based on the relevant documents.
    /// </summary>
    /// <param name="request">The search request containing the query and TopK parameter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A search response containing the LLM answer and source document references.</returns>
    /// <exception cref="Exceptions.EmbeddingException">Thrown when embedding generation fails.</exception>
    /// <exception cref="Exceptions.LlmException">Thrown when LLM response generation fails.</exception>
    Task<SearchResponse> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default);
}
