using System.Net;
using System.Net.Http.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SaludConecta.Iam.IntegrationTests.Infrastructure;

namespace SaludConecta.Iam.IntegrationTests;

[Collection(IamApiCollection.Name)]
public sealed class JwtAndServiceTokenTests(IamApiFactory factory)
{
    [Fact]
    public async Task Should_PublishRsaPublicKey_When_JwksIsRequested()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/.well-known/jwks.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var key = (await response.ReadJsonAsync()).GetProperty("keys")[0];
        Assert.Equal("RSA", key.GetProperty("kty").GetString());
        Assert.Equal("RS256", key.GetProperty("alg").GetString());
        Assert.False(string.IsNullOrEmpty(key.GetProperty("kid").GetString()));
        Assert.False(key.TryGetProperty("d", out _));
    }

    [Fact]
    public async Task Should_IssueServiceTokenVerifiableWithJwks_When_ClientCredentialsAreValid()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/internal/v1/service-tokens",
            new { clientId = "consent-service", clientSecret = "local-consent-secret" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("SERVICE", body.GetProperty("role").GetString());
        Assert.Equal(600, body.GetProperty("expiresIn").GetInt32());
        Assert.False(body.TryGetProperty("refreshToken", out _));

        var jwks = new JsonWebKeySet(await client.GetStringAsync("/.well-known/jwks.json", TestContext.Current.CancellationToken));
        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            body.GetProperty("accessToken").GetString(),
            new TokenValidationParameters
            {
                ValidIssuer = "saludconecta-iam",
                ValidAudience = "saludconecta-api",
                IssuerSigningKeys = jwks.GetSigningKeys(),
            });
        Assert.True(validation.IsValid, validation.Exception?.Message);
        Assert.Equal("consent-service", validation.Claims["sub"]);
    }

    [Fact]
    public async Task Should_Return401ProblemDetails_When_ClientSecretIsWrong()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/internal/v1/service-tokens",
            new { clientId = "consent-service", clientSecret = "wrong" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadJsonAsync();
        Assert.Equal(401, problem.GetProperty("status").GetInt32());
        Assert.True(problem.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Should_Return400_When_ServiceTokenRequestIsIncomplete()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/internal/v1/service-tokens", new { clientId = "consent-service" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.True(problem.GetProperty("errors").TryGetProperty("clientSecret", out _));
    }
}
