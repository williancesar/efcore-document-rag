using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;
using DocumentSearchApi.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocumentSearchApi.Endpoints;

public static class SearchEndpoints
{
    public static RouteGroupBuilder MapSearchEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/", Search)
            .WithName("SemanticSearch")
            .WithSummary("Perform semantic search with AI-generated answer")
            .WithDescription("Finds relevant documents using vector similarity and generates an answer using Claude")
            .Produces<SearchResponse>()
            .ProducesValidationProblem();

        return group;
    }

    private static async Task<Results<Ok<SearchResponse>, ValidationProblem>> Search(
        SearchRequest request,
        IDocumentService documentService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                { "Query", ["Query is required"] }
            });
        }

        if (request.TopK < 1 || request.TopK > 20)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                { "TopK", ["TopK must be between 1 and 20"] }
            });
        }

        var result = await documentService.SearchAsync(request, cancellationToken);
        return TypedResults.Ok(result);
    }
}
