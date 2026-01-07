using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocumentSearchApi.Models.Responses;
using DocumentSearchApi.Tests.Acceptance.Fixtures;

namespace DocumentSearchApi.Tests.Acceptance.Endpoints;

[Collection("WebApplication")]
public class DocumentEndpointTests
{
    private readonly HttpClient _client;

    public DocumentEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UploadDocument_ShouldReturn201Created()
    {
        // Arrange
        using var content = CreateMultipartContent("test.txt", "This is test content.", "Test Document");

        // Act
        var response = await _client.PostAsync("/documents/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task UploadDocument_ShouldReturnDocumentResponse()
    {
        // Arrange
        using var content = CreateMultipartContent("mydoc.txt", "Content of my document.", "My Document");

        // Act
        var response = await _client.PostAsync("/documents/upload", content);
        var result = await response.Content.ReadFromJsonAsync<DocumentResponse>();

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("My Document");
        result.Content.Should().Be("Content of my document.");
        result.Id.Should().NotBeEmpty();
        result.FileName.Should().Be("mydoc.txt");
    }

    [Fact]
    public async Task UploadDocument_WithoutFile_ShouldReturnValidationError()
    {
        // Arrange
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("Some Title"), "title");

        // Act
        var response = await _client.PostAsync("/documents/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadDocument_WithUnsupportedFileType_ShouldReturnValidationError()
    {
        // Arrange
        using var content = CreateMultipartContent("test.exe", "Some content", "Title");

        // Act
        var response = await _client.PostAsync("/documents/upload", content);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadDocument_WithoutTitle_ShouldUseFileName()
    {
        // Arrange
        using var content = CreateMultipartContent("my-document.txt", "Some content");

        // Act
        var response = await _client.PostAsync("/documents/upload", content);
        var result = await response.Content.ReadFromJsonAsync<DocumentResponse>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        result!.Title.Should().Be("my-document"); // File name without extension
    }

    [Fact]
    public async Task GetAllDocuments_ShouldReturnOk()
    {
        // Act
        var response = await _client.GetAsync("/documents");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetAllDocuments_ShouldReturnUploadedDocuments()
    {
        // Arrange
        var uniqueTitle = $"Unique Doc {Guid.NewGuid()}";
        using var uploadContent = CreateMultipartContent("test.txt", "Test content", uniqueTitle);
        await _client.PostAsync("/documents/upload", uploadContent);

        // Act
        var response = await _client.GetAsync("/documents");
        var documents = await response.Content.ReadFromJsonAsync<List<DocumentResponse>>();

        // Assert
        documents.Should().NotBeNull();
        documents.Should().Contain(d => d.Title == uniqueTitle);
    }

    [Fact]
    public async Task GetAllDocuments_ShouldReturnOrderedByCreatedAtDescending()
    {
        // Arrange
        using var content1 = CreateMultipartContent("first.txt", "Content 1", $"First {Guid.NewGuid()}");
        await _client.PostAsync("/documents/upload", content1);

        await Task.Delay(100); // Ensure different timestamps

        using var content2 = CreateMultipartContent("second.txt", "Content 2", $"Second {Guid.NewGuid()}");
        await _client.PostAsync("/documents/upload", content2);

        // Act
        var response = await _client.GetAsync("/documents");
        var documents = await response.Content.ReadFromJsonAsync<List<DocumentResponse>>();

        // Assert
        documents.Should().NotBeNull();
        if (documents!.Count >= 2)
        {
            // Most recent should be first
            documents[0].CreatedAt.Should().BeOnOrAfter(documents[1].CreatedAt);
        }
    }

    [Fact]
    public async Task GetSupportedFormats_ShouldReturnSupportedExtensions()
    {
        // Act
        var response = await _client.GetAsync("/documents/supported-formats");
        var formats = await response.Content.ReadFromJsonAsync<List<string>>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        formats.Should().NotBeNull();
        formats.Should().Contain(".pdf");
        formats.Should().Contain(".docx");
        formats.Should().Contain(".txt");
    }

    private static MultipartFormDataContent CreateMultipartContent(string fileName, string fileContent, string? title = null)
    {
        var content = new MultipartFormDataContent();

        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var fileStreamContent = new ByteArrayContent(fileBytes);
        fileStreamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
        content.Add(fileStreamContent, "file", fileName);

        if (title != null)
        {
            content.Add(new StringContent(title), "title");
        }

        return content;
    }
}
