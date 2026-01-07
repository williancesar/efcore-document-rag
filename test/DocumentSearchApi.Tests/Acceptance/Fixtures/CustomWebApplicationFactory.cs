using DocumentSearchApi.Data;
using DocumentSearchApi.Services;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentSearchApi.Tests.Acceptance.Fixtures;

/// <summary>
/// Custom WebApplicationFactory that uses Testcontainers for SQL Server 2025
/// with Full-Text Search support, and mocks external services (OpenAI, Anthropic)
/// for acceptance testing.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string Password = "YourStrong@Passw0rd!";
    private const int SqlServerPort = 1433;

    private readonly IFutureDockerImage _image;
    private IContainer? _sqlContainer;
    private string _connectionString = string.Empty;

    public CustomWebApplicationFactory()
    {
        // Build image from custom Dockerfile that includes SQL Server 2025 with Full-Text Search
        _image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(CommonDirectoryPath.GetSolutionDirectory(), string.Empty)
            .WithDockerfile("Dockerfile.sqlserver")
            .WithName("sqlserver-2025-fts-test")
            .WithCleanUp(false) // Keep image for faster subsequent test runs
            .Build();
    }

    public async Task InitializeAsync()
    {
        // Build the Docker image first
        await _image.CreateAsync();

        // Create and start the container
        _sqlContainer = new ContainerBuilder(_image)
            .WithPortBinding(SqlServerPort, true)
            .WithEnvironment("ACCEPT_EULA", "Y")
            .WithEnvironment("MSSQL_SA_PASSWORD", Password)
            .WithEnvironment("MSSQL_PID", "Developer")
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilCommandIsCompleted("/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", Password, "-C", "-Q", "SELECT 1"))
            .Build();

        await _sqlContainer.StartAsync();

        var host = _sqlContainer.Hostname;
        var port = _sqlContainer.GetMappedPublicPort(SqlServerPort);
        _connectionString = $"Server={host},{port};Database=AcceptanceTestDb;User Id=sa;Password={Password};TrustServerCertificate=True;";

        // Wait for SQL Server to be fully ready
        await Task.Delay(2000);
    }

    public new async Task DisposeAsync()
    {
        if (_sqlContainer != null)
        {
            await _sqlContainer.DisposeAsync();
        }
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add DbContext with test container connection string
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(_connectionString);
            });

            // Mock embedding service
            var mockEmbeddingService = Substitute.For<IEmbeddingService>();
            mockEmbeddingService
                .GenerateEmbeddingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(callInfo =>
                {
                    var embedding = new float[1536];
                    var text = callInfo.Arg<string>();
                    // Generate deterministic embedding based on text hash
                    var hash = text.GetHashCode();
                    for (int i = 0; i < 1536; i++)
                    {
                        embedding[i] = (float)((hash + i) % 1000) / 1000f;
                    }
                    return new ReadOnlyMemory<float>(embedding);
                });

            // Replace embedding service
            var embeddingDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(IEmbeddingService));
            if (embeddingDescriptor != null)
            {
                services.Remove(embeddingDescriptor);
            }
            services.AddScoped<IEmbeddingService>(_ => mockEmbeddingService);

            // Mock LLM service
            var mockLlmService = Substitute.For<ILlmService>();
            mockLlmService
                .GenerateResponseAsync(Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
                .Returns(callInfo =>
                {
                    var query = callInfo.Arg<string>();
                    return $"This is a mock response to the query: {query}";
                });

            var llmDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(ILlmService));
            if (llmDescriptor != null)
            {
                services.Remove(llmDescriptor);
            }
            services.AddScoped<ILlmService>(_ => mockLlmService);

            // Apply migrations to create schema and Full-Text indexes
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var maxRetries = 10;
            for (var i = 0; i < maxRetries; i++)
            {
                try
                {
                    db.Database.Migrate();
                    break;
                }
                catch (Exception) when (i < maxRetries - 1)
                {
                    Thread.Sleep(2000);
                }
            }
        });
    }
}

[CollectionDefinition("WebApplication")]
public class WebApplicationCollection : ICollectionFixture<CustomWebApplicationFactory>
{
}
