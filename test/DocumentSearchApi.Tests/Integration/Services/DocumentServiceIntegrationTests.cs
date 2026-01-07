using System.Text;
using DocumentSearchApi.Data;
using DocumentSearchApi.Entities;
using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Options;
using DocumentSearchApi.Services;
using DocumentSearchApi.Tests.Integration.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlTypes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocumentSearchApi.Tests.Integration.Services;

[Collection("SqlServer")]
public class DocumentServiceIntegrationTests
{
    private readonly SqlServerContainerFixture _fixture;

    public DocumentServiceIntegrationTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
    }

    private static SqlVector<float> CreateMockEmbedding()
    {
        var embedding = new float[1536];
        Array.Fill(embedding, 0.5f);
        return new SqlVector<float>(embedding);
    }

    private static IOptions<HybridSearchOptions> CreateDefaultSearchOptions()
    {
        return Microsoft.Extensions.Options.Options.Create(new HybridSearchOptions());
    }

    [Fact]
    public async Task GetAllDocumentsAsync_ShouldReturnDocuments_OrderedByCreatedAtDescending()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        // Add test documents
        var doc1 = new Document
        {
            Id = Guid.NewGuid(),
            Title = "Old Document",
            Content = "Old content",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var doc2 = new Document
        {
            Id = Guid.NewGuid(),
            Title = "New Document",
            Content = "New content",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow
        };

        context.Documents.AddRange(doc1, doc2);
        await context.SaveChangesAsync();

        var mockEmbeddingService = Substitute.For<IEmbeddingService>();
        var mockTextExtractionService = Substitute.For<ITextExtractionService>();
        var mockLlmService = Substitute.For<ILlmService>();
        var mockLogger = Substitute.For<ILogger<DocumentService>>();
        var searchOptions = CreateDefaultSearchOptions();

        var service = new DocumentService(context, mockEmbeddingService, mockTextExtractionService, mockLlmService, searchOptions, mockLogger);

        // Act
        var results = await service.GetAllDocumentsAsync();

        // Assert
        results.Should().NotBeEmpty();
        // Results should be ordered by CreatedAt descending
        var orderedResults = results.OrderByDescending(r => r.CreatedAt).ToList();
        results.Should().BeEquivalentTo(orderedResults, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task UploadDocumentAsync_ShouldCreateDocument_WithEmbedding()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        var mockEmbedding = new float[1536];
        Array.Fill(mockEmbedding, 0.5f);

        var mockEmbeddingService = Substitute.For<IEmbeddingService>();
        mockEmbeddingService
            .GenerateEmbeddingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadOnlyMemory<float>(mockEmbedding));

        var mockTextExtractionService = Substitute.For<ITextExtractionService>();
        mockTextExtractionService
            .ExtractTextAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns("Test Content for embedding");

        var mockLlmService = Substitute.For<ILlmService>();
        var mockLogger = Substitute.For<ILogger<DocumentService>>();
        var searchOptions = CreateDefaultSearchOptions();

        var service = new DocumentService(context, mockEmbeddingService, mockTextExtractionService, mockLlmService, searchOptions, mockLogger);

        // Create mock file
        var mockFile = CreateMockFile("test.txt", "Test Content for embedding");
        var request = new DocumentUploadRequest
        {
            File = mockFile,
            Title = "Test Title"
        };

        // Act
        var result = await service.UploadDocumentAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("Test Title");
        result.Content.Should().Be("Test Content for embedding");
        result.Id.Should().NotBeEmpty();
        result.FileName.Should().Be("test.txt");

        // Verify document was saved
        var savedDoc = await context.Documents.FindAsync(result.Id);
        savedDoc.Should().NotBeNull();

        // Verify text extraction was called
        await mockTextExtractionService.Received(1)
            .ExtractTextAsync(Arg.Any<Stream>(), "test.txt", Arg.Any<CancellationToken>());

        // Verify embedding service was called
        await mockEmbeddingService.Received(1)
            .GenerateEmbeddingAsync("Test Content for embedding", Arg.Any<CancellationToken>());
    }

    private static IFormFile CreateMockFile(string fileName, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);

        var mockFile = Substitute.For<IFormFile>();
        mockFile.FileName.Returns(fileName);
        mockFile.Length.Returns(bytes.Length);
        mockFile.ContentType.Returns("text/plain");
        mockFile.OpenReadStream().Returns(stream);

        return mockFile;
    }
}
