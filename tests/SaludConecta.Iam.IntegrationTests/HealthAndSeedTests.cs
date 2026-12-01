using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Infrastructure.Persistence;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

[Collection(IamApiCollection.Name)]
public sealed class HealthAndSeedTests(IamApiFactory factory)
{
    [Fact]
    public async Task Should_ReturnHealthy_When_DatabaseIsReachable()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
    }

    [Fact]
    public async Task Should_EchoCorrelationId_When_RequestCarriesOne()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("X-Correlation-Id", "test-correlation-1");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("test-correlation-1", response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task Should_LoadSeedData_When_SeedIsEnabled()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(10, await db.Establishments.CountAsync(cancellationToken));
        // Other tests register patients on the same database: check the seeded ids, not totals.
        Guid[] seededPatientIds =
        [
            Guid.Parse("22222222-0000-0000-0000-000000000001"),
            Guid.Parse("22222222-0000-0000-0000-000000000002"),
            Guid.Parse("22222222-0000-0000-0000-000000000003"),
        ];
        Assert.Equal(3, await db.PatientIdentities.CountAsync(i => seededPatientIds.Contains(i.PatientId), cancellationToken));
        Assert.Equal(4, await db.ServiceClients.CountAsync(cancellationToken));
        Assert.Equal(1, await db.UserAccounts.CountAsync(a => a.Role == UserRole.ADMIN, cancellationToken));
        var rosa = await db.UserAccounts.SingleAsync(a => a.PatientId == Guid.Parse("22222222-0000-0000-0000-000000000001"), cancellationToken);
        Assert.Equal(UserRole.PATIENT, rosa.Role);
        Assert.NotEqual("Demo1234!", rosa.PasswordHash);
    }

    [Fact]
    public async Task Should_NotDuplicateData_When_SeedRunsTwice()
    {
        await factory.Services.InitializeDatabaseAsync(TestContext.Current.CancellationToken);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
        Assert.Equal(10, await db.Establishments.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(4, await db.ServiceClients.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await db.UserAccounts.CountAsync(a => a.Role == UserRole.ADMIN, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Should_ServeOpenApiDocument_When_Requested()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Should_ServeSwaggerUiAnonymously_When_Requested()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
