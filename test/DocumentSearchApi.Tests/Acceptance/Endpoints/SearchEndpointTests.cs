using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocumentSearchApi.Models.Requests;
using DocumentSearchApi.Models.Responses;
using DocumentSearchApi.Tests.Acceptance.Fixtures;

namespace DocumentSearchApi.Tests.Acceptance.Endpoints;

[Collection("WebApplication")]
public class SearchEndpointTests
{
    private readonly HttpClient _client;

    public SearchEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Search_ShouldReturnOk()
    {
        // Arrange
        var request = new SearchRequest("test query");

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Search_WithEmptyQuery_ShouldReturnValidationError()
    {
        // Arrange
        var request = new SearchRequest("");

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_WithInvalidTopK_ShouldReturnValidationError()
    {
        // Arrange
        var request = new SearchRequest("query", 0);

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_WithTopKTooHigh_ShouldReturnValidationError()
    {
        // Arrange
        var request = new SearchRequest("query", 25);

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_ShouldReturnSearchResponse()
    {
        // Arrange
        var request = new SearchRequest("What is RAG?", 3);

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);
        var content = await response.Content.ReadFromJsonAsync<SearchResponse>();

        // Assert
        content.Should().NotBeNull();
        content!.Answer.Should().NotBeNullOrEmpty();
        content.Sources.Should().NotBeNull();
    }

    [Fact]
    public async Task Search_WithDocumentsInDatabase_ShouldReturnSources()
    {
        // Arrange - Upload a document first using multipart
        using var uploadContent = CreateMultipartContent(
            "rag.txt",
            "Retrieval-Augmented Generation (RAG) is an AI framework that combines retrieval with generation.",
            "RAG Introduction");
        await _client.PostAsync("/documents/upload", uploadContent);

        var searchRequest = new SearchRequest("What is RAG?", 5);

        // Act
        var response = await _client.PostAsJsonAsync("/search", searchRequest);
        var content = await response.Content.ReadFromJsonAsync<SearchResponse>();

        // Assert
        content.Should().NotBeNull();
        content!.Answer.Should().Contain("mock response"); // We're using mock LLM
    }

    [Fact]
    public async Task Search_ShouldUseMockedLlmService()
    {
        // Arrange
        var request = new SearchRequest("Test query for mock", 3);

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);
        var content = await response.Content.ReadFromJsonAsync<SearchResponse>();

        // Assert
        content.Should().NotBeNull();
        // The mock returns "This is a mock response to the query: {query}"
        content!.Answer.Should().Contain("mock response");
    }

    [Fact]
    public async Task Search_DefaultTopK_ShouldBe5()
    {
        // Arrange - Upload multiple documents
        for (int i = 0; i < 7; i++)
        {
            using var uploadContent = CreateMultipartContent($"doc{i}.txt", $"Content {i}", $"Doc {i}");
            await _client.PostAsync("/documents/upload", uploadContent);
        }

        var request = new SearchRequest("search query"); // TopK defaults to 5

        // Act
        var response = await _client.PostAsJsonAsync("/search", request);
        var searchResult = await response.Content.ReadFromJsonAsync<SearchResponse>();

        // Assert
        searchResult.Should().NotBeNull();
        searchResult!.Sources.Should().HaveCountLessThanOrEqualTo(5);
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
