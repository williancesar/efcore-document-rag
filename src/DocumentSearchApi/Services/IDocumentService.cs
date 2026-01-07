using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;

namespace DocumentSearchApi.Services;

public interface IDocumentService
{
    Task<DocumentResponse> UploadDocumentAsync(
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DocumentResponse>> GetAllDocumentsAsync(
        CancellationToken cancellationToken = default);

    Task<SearchResponse> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default);
}
