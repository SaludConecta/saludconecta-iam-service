using System.Net;
using System.Net.Http.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

/// <summary>features/identity-access.feature · @US002</summary>
[Collection(IamApiCollection.Name)]
public sealed class SessionTests(IamApiFactory factory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Should_ReturnAccessTokenWithRoleAndRefreshToken_When_CredentialsAreValid()
    {
        using var client = factory.CreateClient();

        var response = await client.PostSignInAsync(ApiClientExtensions.PatientEmail);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("PATIENT", body.GetProperty("role").GetString());
        Assert.Equal(600, body.GetProperty("expiresIn").GetInt32());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshToken").GetString()));
        var jwt = new JsonWebToken(body.GetProperty("accessToken").GetString());
        Assert.Equal("PATIENT", jwt.GetClaim("role").Value);
        Assert.Equal("22222222-0000-0000-0000-000000000001", jwt.GetClaim("patientId").Value);
        Assert.True(jwt.TryGetClaim("sid", out _));
    }

    [Fact]
    public async Task Should_IncludeEstablishment_When_ProfessionalSignsIn()
    {
        using var client = factory.CreateClient();

        var tokens = await client.SignInAsync(ApiClientExtensions.ProfessionalEmail);

        var jwt = new JsonWebToken(tokens.AccessToken);
        Assert.Equal("PROFESSIONAL", tokens.Role);
        Assert.Equal("11111111-0000-0000-0000-000000000001", jwt.GetClaim("establishmentId").Value);
    }

    [Fact]
    public async Task Should_LockAccountAndRejectCorrectPassword_When_PasswordIsWrongThreeTimes()
    {
        using var client = factory.CreateClient();
        var email = await client.RegisterPatientAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostSignInAsync(email, "incorrecta-1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostSignInAsync(email, "incorrecta-2")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.PostSignInAsync(email, "incorrecta-3")).StatusCode);

        var withCorrectPassword = await client.PostSignInAsync(email);

        Assert.Equal(HttpStatusCode.Locked, withCorrectPassword.StatusCode);
        Assert.Equal(423, (await withCorrectPassword.ReadJsonAsync()).GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Should_InvalidateRefreshToken_When_UserSignsOut()
    {
        using var client = factory.CreateClient();
        var tokens = await client.SignInAsync(await client.RegisterPatientAsync());
        client.WithBearer(tokens.AccessToken);

        var signOut = await client.DeleteAsync("/api/v1/sessions/current", Cancellation);
        var refresh = await client.PostAsJsonAsync("/api/v1/sessions/refresh", new { refreshToken = tokens.RefreshToken }, Cancellation);
        var signOutAgain = await client.DeleteAsync("/api/v1/sessions/current", Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, signOutAgain.StatusCode);
    }

    [Fact]
    public async Task Should_RotateRefreshToken_When_SessionIsRefreshed()
    {
        using var client = factory.CreateClient();
        var tokens = await client.SignInAsync(await client.RegisterPatientAsync());

        var first = await client.PostAsJsonAsync("/api/v1/sessions/refresh", new { refreshToken = tokens.RefreshToken }, Cancellation);
        var reused = await client.PostAsJsonAsync("/api/v1/sessions/refresh", new { refreshToken = tokens.RefreshToken }, Cancellation);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var renewed = await first.ReadJsonAsync();
        Assert.NotEqual(tokens.RefreshToken, renewed.GetProperty("refreshToken").GetString());
        Assert.Equal("PATIENT", renewed.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
    }

    [Fact]
    public async Task Should_Return401_When_SignOutHasNoToken()
    {
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/v1/sessions/current", Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Should_Return401_When_PasswordIsWrongForUnknownEmail()
    {
        using var client = factory.CreateClient();

        var response = await client.PostSignInAsync("nadie@demo.saludconecta.pe");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Correo o contraseña incorrectos.", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }
}
