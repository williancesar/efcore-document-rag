using System.Net;
using System.Text.Json;
using Anthropic.SDK;
using DocumentSearchApi.Data;
using DocumentSearchApi.Endpoints;
using DocumentSearchApi.Exceptions;
using DocumentSearchApi.Options;
using DocumentSearchApi.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using OpenAI.Embeddings;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configure HybridSearch options
builder.Services.Configure<HybridSearchOptions>(
    builder.Configuration.GetSection(HybridSearchOptions.SectionName));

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

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:3000", "http://localhost:5173"];
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Configure Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("database");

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

// Configure ProblemDetails for error responses
builder.Services.AddProblemDetails();

var app = builder.Build();

// Configure global exception handler
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
        var exception = exceptionHandlerFeature?.Error;

        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(exception, "An unhandled exception occurred");

        var (statusCode, title, detail) = exception switch
        {
            DocumentNotFoundException e => (StatusCodes.Status404NotFound, "Document Not Found", e.Message),
            TextExtractionException e => (StatusCodes.Status400BadRequest, "Text Extraction Failed", e.Message),
            EmbeddingException => (StatusCodes.Status502BadGateway, "Embedding Service Error", "Failed to generate embeddings. Please try again."),
            LlmException => (StatusCodes.Status502BadGateway, "LLM Service Error", "Failed to generate response. Please try again."),
            PromptInjectionException => (StatusCodes.Status400BadRequest, "Invalid Input", "Your input contains invalid patterns."),
            OperationCanceledException => (StatusCodes.Status408RequestTimeout, "Request Timeout", "The request was cancelled."),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
        };

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problemDetails = new
        {
            type = $"https://httpstatuses.com/{statusCode}",
            title,
            status = statusCode,
            detail,
            instance = context.Request.Path.Value
        };

        await context.Response.WriteAsJsonAsync(problemDetails, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    });
});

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
app.UseCors();

// Map endpoints
app.MapGroup("/documents")
   .MapDocumentEndpoints()
   .WithTags("Documents");

app.MapGroup("/search")
   .MapSearchEndpoints()
   .WithTags("Search");

// Health check endpoints
app.MapHealthChecks("/health");

app.MapGet("/health/live", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
   .WithName("LivenessCheck")
   .WithTags("Health");

app.Run();

// Make Program accessible for WebApplicationFactory in tests
public partial class Program { }
