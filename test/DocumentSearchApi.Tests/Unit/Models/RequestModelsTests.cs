using DocumentSearchApi.Models.Requests;
using Microsoft.AspNetCore.Http;

namespace DocumentSearchApi.Tests.Unit.Models;

public class RequestModelsTests
{
    [Fact]
    public void DocumentUploadRequest_ShouldHaveFileProperty()
    {
        // Arrange & Act
        var request = new DocumentUploadRequest();

        // Assert
        request.File.Should().BeNull();
        request.Title.Should().BeNull();
    }

    [Fact]
    public void DocumentUploadRequest_ShouldAllowSettingProperties()
    {
        // Arrange
        var mockFile = Substitute.For<IFormFile>();
        mockFile.FileName.Returns("test.pdf");
        mockFile.Length.Returns(1024);

        // Act
        var request = new DocumentUploadRequest
        {
            File = mockFile,
            Title = "Custom Title"
        };

        // Assert
        request.File.Should().NotBeNull();
        request.File.FileName.Should().Be("test.pdf");
        request.Title.Should().Be("Custom Title");
    }

    [Fact]
    public void SearchRequest_ShouldHaveDefaultTopK()
    {
        // Arrange & Act
        var request = new SearchRequest("test query");

        // Assert
        request.Query.Should().Be("test query");
        request.TopK.Should().Be(5); // Default value
    }

    [Fact]
    public void SearchRequest_ShouldAllowCustomTopK()
    {
        // Arrange & Act
        var request = new SearchRequest("test query", 10);

        // Assert
        request.TopK.Should().Be(10);
    }
}
