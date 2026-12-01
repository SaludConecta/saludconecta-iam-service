using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace SaludConecta.Iam.IntegrationTests.Infrastructure;

/// <summary>Runs the API against real PostgreSQL and RabbitMQ containers (Testcontainers).</summary>
public sealed class IamApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string RabbitUser = "saludconecta";
    public const string RabbitPassword = "saludconecta_test";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16")
        .WithDatabase("iam_db")
        .WithUsername("iam_user")
        .WithPassword("iam_test")
        .Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management")
        .WithUsername(RabbitUser)
        .WithPassword(RabbitPassword)
        .Build();

    public string RabbitHost => _rabbitMq.Hostname;

    public int RabbitPort => _rabbitMq.GetMappedPublicPort(5672);

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
        _ = Services; // Starts the host: migrations + seed.
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Seed:Enabled", "true");
        builder.UseSetting("Seed:Path", Path.Combine(AppContext.BaseDirectory, "TestData", "users.json"));
        builder.UseSetting("RabbitMq:Host", _rabbitMq.Hostname);
        builder.UseSetting("RabbitMq:Port", _rabbitMq.GetMappedPublicPort(5672).ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.UseSetting("RabbitMq:Username", RabbitUser);
        builder.UseSetting("RabbitMq:Password", RabbitPassword);
        builder.UseSetting("Outbox:PollingIntervalMilliseconds", "200");
        builder.UseSetting("Auth:GenerateSigningKeyIfMissing", "true");
        builder.UseSetting("Auth:SigningKeyPath", Path.Combine(Path.GetTempPath(), $"iam-it-{Guid.NewGuid():N}", "signing.pem"));
    }

}

[CollectionDefinition(Name)]
public sealed class IamApiCollection : ICollectionFixture<IamApiFactory>
{
    public const string Name = "IAM API";
}
