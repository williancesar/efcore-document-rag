using DocumentSearchApi.Data;
using DocumentSearchApi.Entities;
using DocumentSearchApi.Exceptions;
using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;
using DocumentSearchApi.Options;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DocumentSearchApi.Services;

/// <summary>
/// Service for document management and hybrid search operations.
/// </summary>
public class DocumentService(
    ApplicationDbContext dbContext,
    IEmbeddingService embeddingService,
    ITextExtractionService textExtractionService,
    ILlmService llmService,
    IOptions<HybridSearchOptions> searchOptions,
    ILogger<DocumentService> logger) : IDocumentService
{
    private readonly HybridSearchOptions _searchOptions = searchOptions.Value;

    /// <inheritdoc />
    public async Task<DocumentResponse> UploadDocumentAsync(
        DocumentUploadRequest request,
        CancellationToken cancellationToken = default)
    {
        var fileName = request.File.FileName;
        var title = !string.IsNullOrWhiteSpace(request.Title)
            ? request.Title
            : Path.GetFileNameWithoutExtension(fileName);

        logger.LogInformation("Uploading document: {Title} (file: {FileName})", title, fileName);

        // Extract text from file
        await using var fileStream = request.File.OpenReadStream();
        var content = await textExtractionService.ExtractTextAsync(fileStream, fileName, cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new TextExtractionException("Could not extract any text from the uploaded file", fileName);
        }

        logger.LogInformation("Extracted {CharCount} characters from file", content.Length);

        // Generate embeddings
        var embeddingVector = await embeddingService.GenerateEmbeddingAsync(content, cancellationToken);

        var document = new Document
        {
            Id = Guid.NewGuid(),
            Title = title,
            Content = content,
            FileName = fileName,
            ContentType = request.File.ContentType,
            FileSizeBytes = request.File.Length,
            Embedding = new SqlVector<float>(embeddingVector.ToArray()),
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Document uploaded successfully: {Id}", document.Id);

        return new DocumentResponse(
            document.Id,
            document.Title,
            document.Content,
            document.FileName,
            document.ContentType,
            document.FileSizeBytes,
            document.CreatedAt);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentResponse>> GetAllDocumentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Documents
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DocumentResponse(
                d.Id,
                d.Title,
                d.Content,
                d.FileName,
                d.ContentType,
                d.FileSizeBytes,
                d.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SearchResponse> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Hybrid search initiated with query length {QueryLength}", request.Query.Length);
        logger.LogDebug("Search query: {Query}", request.Query);

        // Generate embedding for vector search
        var queryEmbedding = await embeddingService.GenerateEmbeddingAsync(
            request.Query,
            cancellationToken);

        var queryVector = new SqlVector<float>(queryEmbedding.ToArray());

        // Get vector search results with ranking (filtered by similarity threshold)
        var vectorResults = await GetVectorSearchResultsAsync(queryVector, request.TopK * 2, cancellationToken);

        logger.LogDebug("Vector search returned {Count} results", vectorResults.Count);

        // Get full-text search results with ranking
        var fullTextResults = await GetFullTextSearchResultsAsync(request.Query, request.TopK * 2, cancellationToken);

        logger.LogDebug("Full-text search returned {Count} results", fullTextResults.Count);

        // Apply weighted RRF to combine results
        var fusedResults = ApplyWeightedReciprocalRankFusion(vectorResults, fullTextResults, request.TopK);

        if (fusedResults.Count == 0)
        {
            return new SearchResponse(
                "No relevant documents found in the knowledge base.",
                []);
        }

        // Fetch full document data for top results
        var documentIds = fusedResults.Select(r => r.DocumentId).ToList();
        var documents = await dbContext.Documents
            .Where(d => documentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        // Prepare context for LLM (only include documents above threshold)
        var relevantResults = fusedResults
            .Where(r => documents.ContainsKey(r.DocumentId))
            .ToList();

        var contextDocuments = relevantResults
            .Select(r => $"Title: {documents[r.DocumentId].Title}\nContent: {documents[r.DocumentId].Content}");

        // Generate answer using Claude
        var answer = await llmService.GenerateResponseAsync(
            request.Query,
            contextDocuments,
            cancellationToken);

        // Build source references with individual scores for transparency
        var sources = relevantResults
            .Select(r => new SourceDocumentReference(
                r.DocumentId,
                documents[r.DocumentId].Title,
                r.CombinedScore,
                r.VectorScore,
                r.FullTextScore))
            .ToList();

        return new SearchResponse(answer, sources);
    }

    private async Task<List<RankedResult>> GetVectorSearchResultsAsync(
        SqlVector<float> queryVector,
        int limit,
        CancellationToken cancellationToken)
    {
        var results = await dbContext.Documents
            .Select(d => new
            {
                d.Id,
                Distance = EF.Functions.VectorDistance("cosine", d.Embedding, queryVector)
            })
            .OrderBy(x => x.Distance)
            .Take(limit)
            .ToListAsync(cancellationToken);

        // Filter by similarity threshold and assign ranks
        return results
            .Select(r => new { r.Id, Similarity = 1.0 - r.Distance })
            .Where(r => r.Similarity >= _searchOptions.VectorSimilarityThreshold)
            .Select((r, index) => new RankedResult(r.Id, index + 1, r.Similarity))
            .ToList();
    }

    private async Task<List<RankedResult>> GetFullTextSearchResultsAsync(
        string query,
        int limit,
        CancellationToken cancellationToken)
    {
        // Use raw SQL for full-text search with FREETEXTTABLE
        var sql = """
            SELECT d.Id, ft.[RANK] as FtRank
            FROM Documents d
            INNER JOIN FREETEXTTABLE(Documents, (Title, Content), {0}) AS ft
            ON d.Id = ft.[KEY]
            ORDER BY ft.[RANK] DESC
            OFFSET 0 ROWS FETCH NEXT {1} ROWS ONLY
            """;

        var results = await dbContext.Database
            .SqlQueryRaw<FullTextResult>(sql, query, limit)
            .ToListAsync(cancellationToken);

        // Normalize FT rank to 0-1 range (SQL Server FT ranks are typically 0-1000)
        var maxRank = results.Count > 0 ? results.Max(r => r.FtRank) : 1;

        return results
            .Select((r, index) => new RankedResult(r.Id, index + 1, (double)r.FtRank / maxRank))
            .ToList();
    }

    private List<FusedResult> ApplyWeightedReciprocalRankFusion(
        List<RankedResult> vectorResults,
        List<RankedResult> fullTextResults,
        int topK)
    {
        var combinedScores = new Dictionary<Guid, double>();
        var vectorScores = new Dictionary<Guid, double>();
        var fullTextScores = new Dictionary<Guid, double>();

        // Calculate weighted RRF scores for vector results
        foreach (var result in vectorResults)
        {
            var rrfScore = _searchOptions.VectorWeight * (1.0 / (_searchOptions.RrfK + result.Rank));
            combinedScores[result.DocumentId] = combinedScores.GetValueOrDefault(result.DocumentId) + rrfScore;
            vectorScores[result.DocumentId] = result.Score; // Store actual similarity score
        }

        // Calculate weighted RRF scores for full-text results
        foreach (var result in fullTextResults)
        {
            var rrfScore = _searchOptions.FullTextWeight * (1.0 / (_searchOptions.RrfK + result.Rank));
            combinedScores[result.DocumentId] = combinedScores.GetValueOrDefault(result.DocumentId) + rrfScore;
            fullTextScores[result.DocumentId] = result.Score; // Store normalized FT score
        }

        // Sort by combined RRF score, filter by minimum threshold, and take top K
        return combinedScores
            .Where(kvp => kvp.Value >= _searchOptions.MinCombinedScoreThreshold)
            .OrderByDescending(kvp => kvp.Value)
            .Take(topK)
            .Select(kvp => new FusedResult(
                kvp.Key,
                kvp.Value,
                vectorScores.TryGetValue(kvp.Key, out var vs) ? vs : null,
                fullTextScores.TryGetValue(kvp.Key, out var fts) ? fts : null))
            .ToList();
    }

    private record RankedResult(Guid DocumentId, int Rank, double Score);
    private record FusedResult(Guid DocumentId, double CombinedScore, double? VectorScore, double? FullTextScore);
}

/// <summary>
/// DTO for full-text search raw SQL result.
/// </summary>
public class FullTextResult
{
    /// <summary>
    /// Gets or sets the document ID.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the full-text search rank.
    /// </summary>
    public int FtRank { get; set; }
}
