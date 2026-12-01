using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.Infrastructure.Security;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Infrastructure;

public sealed class JwtAccessTokenIssuerTests : IDisposable
{
    private readonly RsaSigningKeyProvider _keys = TestKeys.CreateProvider(TestKeys.NewTempDirectory());
    private readonly FakeTimeProvider _time = new(DateTimeOffset.UtcNow);
    private readonly JwtAccessTokenIssuer _issuer;

    public JwtAccessTokenIssuerTests()
    {
        _issuer = new JwtAccessTokenIssuer(_keys, Options.Create(new JwtOptions()), _time);
    }

    [Fact]
    public async Task Should_IncludePatientClaims_When_IssuingForPatient()
    {
        var patient = AccountFactory.Patient();
        var sessionId = SessionId.New();

        var issued = _issuer.IssueForAccount(patient, sessionId);
        var token = await ValidateAsync(issued.Token);

        Assert.Equal(600, issued.ExpiresInSeconds);
        Assert.Equal(patient.Id.Value.ToString(), token.Subject);
        Assert.Equal("PATIENT", token.GetClaim("role").Value);
        Assert.Equal(patient.PatientId.ToString(), token.GetClaim("patientId").Value);
        Assert.Equal(sessionId.Value.ToString(), token.GetClaim("sid").Value);
        Assert.False(token.TryGetClaim("establishmentId", out _));
        Assert.Equal(_keys.KeyId, token.Kid);
        Assert.Equal("RS256", token.Alg);
    }

    [Fact]
    public async Task Should_IncludeEstablishment_When_IssuingForProfessional()
    {
        var professional = AccountFactory.Professional();

        var token = await ValidateAsync(_issuer.IssueForAccount(professional, SessionId.New()).Token);

        Assert.Equal("PROFESSIONAL", token.GetClaim("role").Value);
        Assert.Equal(AccountFactory.SantaRosa.Value.ToString(), token.GetClaim("establishmentId").Value);
        Assert.False(token.TryGetClaim("patientId", out _));
    }

    [Fact]
    public async Task Should_UseServiceRole_When_IssuingForServiceClient()
    {
        var token = await ValidateAsync(_issuer.IssueForService("consent-service").Token);

        Assert.Equal("consent-service", token.Subject);
        Assert.Equal("SERVICE", token.GetClaim("role").Value);
    }

    public void Dispose() => _keys.Dispose();

    private async Task<JsonWebToken> ValidateAsync(string token)
    {
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "saludconecta-iam",
            ValidAudience = "saludconecta-api",
            IssuerSigningKey = _keys.ValidationKey,
        });
        Assert.True(result.IsValid, result.Exception?.Message);
        return (JsonWebToken)result.SecurityToken;
    }
}
