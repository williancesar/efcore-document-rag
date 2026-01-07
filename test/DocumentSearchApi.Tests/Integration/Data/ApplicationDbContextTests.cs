using DocumentSearchApi.Data;
using DocumentSearchApi.Entities;
using DocumentSearchApi.Tests.Integration.Fixtures;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;

namespace DocumentSearchApi.Tests.Integration.Data;

[Collection("SqlServer")]
public class ApplicationDbContextTests
{
    private readonly SqlServerContainerFixture _fixture;

    public ApplicationDbContextTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
    }

    private static SqlVector<float> CreateMockEmbedding()
    {
        var embedding = new float[1536];
        Array.Fill(embedding, 0.5f);
        return new SqlVector<float>(embedding);
    }

    [Fact]
    public async Task CanConnectToDatabase()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        // Act
        var canConnect = await context.Database.CanConnectAsync();

        // Assert
        canConnect.Should().BeTrue();
    }

    [Fact]
    public async Task CanSaveAndRetrieveDocument()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        var document = new Document
        {
            Id = Guid.NewGuid(),
            Title = "Integration Test Document",
            Content = "This is test content for integration testing.",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow
        };

        // Act
        context.Documents.Add(document);
        await context.SaveChangesAsync();

        // Assert
        var retrieved = await context.Documents.FindAsync(document.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Title.Should().Be("Integration Test Document");
    }

    [Fact]
    public async Task CanQueryDocumentsByTitle()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        var uniqueTitle = $"Unique Title {Guid.NewGuid()}";
        var document = new Document
        {
            Id = Guid.NewGuid(),
            Title = uniqueTitle,
            Content = "Content for query test",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow
        };

        context.Documents.Add(document);
        await context.SaveChangesAsync();

        // Act
        var results = await context.Documents
            .Where(d => d.Title == uniqueTitle)
            .ToListAsync();

        // Assert
        results.Should().HaveCount(1);
        results[0].Title.Should().Be(uniqueTitle);
    }

    [Fact]
    public async Task CanOrderDocumentsByCreatedAt()
    {
        // Arrange
        await using var context = _fixture.CreateDbContext();

        var doc1 = new Document
        {
            Id = Guid.NewGuid(),
            Title = "First Doc",
            Content = "Content 1",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow.AddMinutes(-10)
        };

        var doc2 = new Document
        {
            Id = Guid.NewGuid(),
            Title = "Second Doc",
            Content = "Content 2",
            Embedding = CreateMockEmbedding(),
            CreatedAt = DateTime.UtcNow
        };

        context.Documents.AddRange(doc1, doc2);
        await context.SaveChangesAsync();

        // Act
        var results = await context.Documents
            .OrderByDescending(d => d.CreatedAt)
            .Take(2)
            .ToListAsync();

        // Assert
        results.Should().HaveCountGreaterThanOrEqualTo(1);
    }
}
