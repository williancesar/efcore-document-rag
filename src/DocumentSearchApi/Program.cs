using Anthropic.SDK;
using DocumentSearchApi.Data;
using DocumentSearchApi.Endpoints;
using DocumentSearchApi.Services;
using Microsoft.EntityFrameworkCore;
using OpenAI.Embeddings;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configure EF Core with SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(3)));

// Configure OpenAI Embedding Client
builder.Services.AddSingleton(sp =>
{
    var apiKey = builder.Configuration["OpenAI:ApiKey"]
        ?? throw new InvalidOperationException("OpenAI:ApiKey is required");
    var model = builder.Configuration["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";
    return new EmbeddingClient(model, apiKey);
});

// Configure Anthropic Client
builder.Services.AddSingleton(sp =>
{
    var apiKey = builder.Configuration["Anthropic:ApiKey"]
        ?? throw new InvalidOperationException("Anthropic:ApiKey is required");
    return new AnthropicClient(apiKey);
});

// Register services
builder.Services.AddScoped<ITextExtractionService, TextExtractionService>();
builder.Services.AddScoped<IEmbeddingService, EmbeddingService>();
builder.Services.AddScoped<ILlmService, LlmService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();

// Configure OpenAPI
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Document RAG API";
        document.Info.Version = "v1";
        document.Info.Description = "RAG API using EF Core 10, SQL Server 2025 vectors, OpenAI embeddings, and Claude";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Document RAG API")
               .WithTheme(ScalarTheme.Moon)
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

app.UseHttpsRedirection();

// Map endpoints
app.MapGroup("/documents")
   .MapDocumentEndpoints()
   .WithTags("Documents");

app.MapGroup("/search")
   .MapSearchEndpoints()
   .WithTags("Search");

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
   .WithName("HealthCheck")
   .WithTags("Health");

app.Run();

// Make Program accessible for WebApplicationFactory in tests
public partial class Program { }
