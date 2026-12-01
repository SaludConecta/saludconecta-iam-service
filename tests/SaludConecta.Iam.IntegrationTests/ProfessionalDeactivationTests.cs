using System.Net;
using System.Net.Http.Json;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>features/identity-access.feature · @US005</summary>
[Collection(IamApiCollection.Name)]
public sealed class ProfessionalDeactivationTests(IamApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private async Task<(HttpClient Admin, string AccountId, string Email)> RegisterProfessionalAsync()
    {
        var admin = factory.CreateClient();
        admin.WithBearer((await admin.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);
        var email = TestData.NewEmail("medico");
        var response = await admin.PostAsJsonAsync("/api/v1/professional-accounts", ProfessionalRegistrationTests.Request(email: email), Cancellation);
        response.EnsureSuccessStatusCode();
        return (admin, (await response.ReadJsonAsync()).GetProperty("accountId").GetString()!, email);
    }

    [Fact]
    public async Task Should_InactivateRevokeSessionsAndPublishEvent_When_AdminDeactivatesProfessional()
    {
        await using var events = await EventCapture.StartAsync(factory);
        var (admin, accountId, email) = await RegisterProfessionalAsync();
        using var professional = factory.CreateClient();
        var tokens = await professional.SignInAsync(email, "Temporal123!");

        var response = await admin.PatchAsJsonAsync(
            $"/api/v1/professional-accounts/{accountId}/deactivation", new { reason = "Cese de funciones" }, Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("INACTIVE", (await response.ReadJsonAsync()).GetProperty("status").GetString());

        var refresh = await professional.PostAsJsonAsync("/api/v1/sessions/refresh", new { refreshToken = tokens.RefreshToken }, Cancellation);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        professional.WithBearer(tokens.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await professional.DeleteAsync("/api/v1/sessions/current", Cancellation)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await professional.PostSignInAsync(email, "Temporal123!")).StatusCode);

        var envelope = await events.WaitForAsync("ProfessionalDeactivatedEvent", payload => payload.GetProperty("accountId").GetString() == accountId);
        var payload = envelope.GetProperty("payload");
        Assert.Equal("11111111-0000-0000-0000-000000000002", payload.GetProperty("establishmentId").GetString());
        Assert.True(payload.TryGetProperty("deactivatedAt", out _));
        admin.Dispose();
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_ProfessionalIsAlreadyInactive()
    {
        var (admin, accountId, _) = await RegisterProfessionalAsync();
        await admin.PatchAsJsonAsync($"/api/v1/professional-accounts/{accountId}/deactivation", new { reason = "Cese" }, Cancellation);

        var again = await admin.PatchAsJsonAsync($"/api/v1/professional-accounts/{accountId}/deactivation", new { reason = "Cese" }, Cancellation);

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        admin.Dispose();
    }

    [Fact]
    public async Task Should_Return400_When_ReasonIsMissing()
    {
        var (admin, accountId, _) = await RegisterProfessionalAsync();

        var response = await admin.PatchAsJsonAsync($"/api/v1/professional-accounts/{accountId}/deactivation", new { reason = " " }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        admin.Dispose();
    }

    [Fact]
    public async Task Should_ReturnDetail_When_AdminRequestsProfessional()
    {
        var (admin, accountId, email) = await RegisterProfessionalAsync();

        var response = await admin.GetAsync($"/api/v1/professional-accounts/{accountId}", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(email, body.GetProperty("email").GetString());
        Assert.Equal("NURSE", body.GetProperty("profession").GetString());
        Assert.Equal("ACTIVE", body.GetProperty("status").GetString());
        admin.Dispose();
    }

    [Fact]
    public async Task Should_Return404_When_ProfessionalDoesNotExist()
    {
        using var admin = factory.CreateClient();
        admin.WithBearer((await admin.SignInAsync(ApiClientExtensions.AdminEmail)).AccessToken);

        var response = await admin.GetAsync($"/api/v1/professional-accounts/{Guid.NewGuid()}", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return403_When_ProfessionalTriesToDeactivate()
    {
        var (admin, accountId, _) = await RegisterProfessionalAsync();
        using var professional = factory.CreateClient();
        professional.WithBearer((await professional.SignInAsync(ApiClientExtensions.ProfessionalEmail)).AccessToken);

        var response = await professional.PatchAsJsonAsync($"/api/v1/professional-accounts/{accountId}/deactivation", new { reason = "x" }, Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        admin.Dispose();
    }
}
