using DocumentSearchApi.Models.Responses;

namespace DocumentSearchApi.Tests.Unit.Models;

public class ResponseModelsTests
{
    [Fact]
    public void DocumentResponse_ShouldStoreAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;

        // Act
        var response = new DocumentResponse(
            id,
            "Title",
            "Content",
            "test.pdf",
            "application/pdf",
            1024,
            createdAt);

        // Assert
        response.Id.Should().Be(id);
        response.Title.Should().Be("Title");
        response.Content.Should().Be("Content");
        response.FileName.Should().Be("test.pdf");
        response.ContentType.Should().Be("application/pdf");
        response.FileSizeBytes.Should().Be(1024);
        response.CreatedAt.Should().Be(createdAt);
    }

    [Fact]
    public void DocumentResponse_ShouldAllowNullFileMetadata()
    {
        // Arrange & Act
        var response = new DocumentResponse(
            Guid.NewGuid(),
            "Title",
            "Content",
            null,
            null,
            null,
            DateTime.UtcNow);

        // Assert
        response.FileName.Should().BeNull();
        response.ContentType.Should().BeNull();
        response.FileSizeBytes.Should().BeNull();
    }

    [Fact]
    public void SourceDocumentReference_ShouldStoreAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var reference = new SourceDocumentReference(
            id,
            "Source Title",
            CombinedScore: 0.025,
            VectorScore: 0.85,
            FullTextScore: 0.72);

        // Assert
        reference.Id.Should().Be(id);
        reference.Title.Should().Be("Source Title");
        reference.CombinedScore.Should().Be(0.025);
        reference.VectorScore.Should().Be(0.85);
        reference.FullTextScore.Should().Be(0.72);
    }

    [Fact]
    public void SourceDocumentReference_ShouldAllowNullScores()
    {
        // Arrange & Act
        var reference = new SourceDocumentReference(
            Guid.NewGuid(),
            "Title",
            CombinedScore: 0.016,
            VectorScore: 0.75,
            FullTextScore: null);

        // Assert - Document only found via vector search
        reference.VectorScore.Should().Be(0.75);
        reference.FullTextScore.Should().BeNull();
    }

    [Fact]
    public void SearchResponse_ShouldStoreAnswerAndSources()
    {
        // Arrange
        var sources = new List<SourceDocumentReference>
        {
            new(Guid.NewGuid(), "Doc 1", 0.025, 0.95, 0.80),
            new(Guid.NewGuid(), "Doc 2", 0.018, 0.85, 0.60)
        };

        // Act
        var response = new SearchResponse("Generated answer", sources);

        // Assert
        response.Answer.Should().Be("Generated answer");
        response.Sources.Should().HaveCount(2);
        response.Sources[0].CombinedScore.Should().BeGreaterThan(response.Sources[1].CombinedScore);
    }

    [Fact]
    public void SearchResponse_ShouldAllowEmptySources()
    {
        // Arrange & Act
        var response = new SearchResponse("No documents found", []);

        // Assert
        response.Sources.Should().BeEmpty();
    }
}
