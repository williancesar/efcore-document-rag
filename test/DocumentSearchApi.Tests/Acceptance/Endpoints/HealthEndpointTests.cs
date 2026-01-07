using System.Net;
using System.Net.Http.Json;
using DocumentSearchApi.Tests.Acceptance.Fixtures;

namespace DocumentSearchApi.Tests.Acceptance.Endpoints;

[Collection("WebApplication")]
public class HealthEndpointTests
{
    private readonly HttpClient _client;

    public HealthEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnOk()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnHealthyStatus()
    {
        // Act - Using /health/live for JSON response
        var response = await _client.GetAsync("/health/live");
        var content = await response.Content.ReadFromJsonAsync<HealthResponse>();

        // Assert
        content.Should().NotBeNull();
        content!.Status.Should().Be("Healthy");
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnTimestamp()
    {
        // Act - Using /health/live for JSON response
        var response = await _client.GetAsync("/health/live");
        var content = await response.Content.ReadFromJsonAsync<HealthResponse>();

        // Assert
        content!.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task HealthCheck_DatabaseCheck_ShouldReturnOk()
    {
        // Act - The /health endpoint includes database connectivity check
        var response = await _client.GetAsync("/health");
        var content = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        content.Should().Contain("Healthy");
    }

    private record HealthResponse(string Status, DateTime Timestamp);
}
