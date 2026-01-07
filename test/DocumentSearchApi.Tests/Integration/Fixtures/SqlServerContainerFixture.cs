using DocumentSearchApi.Data;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using Microsoft.EntityFrameworkCore;

namespace DocumentSearchApi.Tests.Integration.Fixtures;

/// <summary>
/// Fixture that manages a SQL Server 2025 container for integration tests.
/// Uses a custom Dockerfile that includes Full-Text Search support.
/// </summary>
public class SqlServerContainerFixture : IAsyncLifetime
{
    private const string Password = "YourStrong@Passw0rd!";
    private const int SqlServerPort = 1433;

    private readonly IFutureDockerImage _image;
    private IContainer? _container;
    private string _connectionString = string.Empty;

    public string ConnectionString => _connectionString;

    public SqlServerContainerFixture()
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
        _container = new ContainerBuilder(_image)
            .WithPortBinding(SqlServerPort, true)
            .WithEnvironment("ACCEPT_EULA", "Y")
            .WithEnvironment("MSSQL_SA_PASSWORD", Password)
            .WithEnvironment("MSSQL_PID", "Developer")
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilCommandIsCompleted("/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa", "-P", Password, "-C", "-Q", "SELECT 1"))
            .Build();

        await _container.StartAsync();

        var host = _container.Hostname;
        var port = _container.GetMappedPublicPort(SqlServerPort);
        _connectionString = $"Server={host},{port};Database=TestDb;User Id=sa;Password={Password};TrustServerCertificate=True;";

        // Wait a bit for SQL Server to be fully ready
        await Task.Delay(2000);

        // Create database and apply migrations
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        await using var context = new ApplicationDbContext(options);

        // Apply migrations to create schema and Full-Text indexes
        var maxRetries = 10;
        for (var i = 0; i < maxRetries; i++)
        {
            try
            {
                await context.Database.MigrateAsync();
                break;
            }
            catch (Exception) when (i < maxRetries - 1)
            {
                await Task.Delay(2000);
            }
        }
    }

    public async Task DisposeAsync()
    {
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }
}

[CollectionDefinition("SqlServer")]
public class SqlServerCollection : ICollectionFixture<SqlServerContainerFixture>
{
}
