using DocumentSearchApi.Entities;
using Microsoft.Data.SqlTypes;

namespace DocumentSearchApi.Tests.Unit.Entities;

public class DocumentEntityTests
{
    [Fact]
    public void Document_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var document = new Document();

        // Assert
        document.Id.Should().Be(Guid.Empty);
        document.Title.Should().BeEmpty();
        document.Content.Should().BeEmpty();
        document.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Document_ShouldAcceptEmbeddingVector()
    {
        // Arrange
        var embedding = new float[1536];
        for (int i = 0; i < 1536; i++)
        {
            embedding[i] = i * 0.001f;
        }

        // Act
        var document = new Document
        {
            Id = Guid.NewGuid(),
            Title = "Test Document",
            Content = "Test content",
            Embedding = new SqlVector<float>(embedding)
        };

        // Assert
        document.Embedding.Should().NotBeNull();
    }

    [Fact]
    public void Document_ShouldSetFileMetadata()
    {
        // Arrange & Act
        var document = new Document
        {
            Title = "Test",
            Content = "Content",
            FileName = "test.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = 1024
        };

        // Assert
        document.FileName.Should().Be("test.pdf");
        document.ContentType.Should().Be("application/pdf");
        document.FileSizeBytes.Should().Be(1024);
    }
}
