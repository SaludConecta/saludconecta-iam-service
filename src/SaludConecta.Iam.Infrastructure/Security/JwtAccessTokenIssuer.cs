using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Infrastructure.Security;

public static class IamClaimTypes
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string EstablishmentId = "establishmentId";
    public const string PatientId = "patientId";
    public const string SessionId = "sid";
}

internal sealed class JwtAccessTokenIssuer(
    RsaSigningKeyProvider keyProvider,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider) : IAccessTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };
    private readonly JwtOptions _options = options.Value;

    public IssuedAccessToken IssueForAccount(UserAccount account, SessionId sessionId)
    {
        ArgumentNullException.ThrowIfNull(account);
        var claims = new Dictionary<string, object>
        {
            [IamClaimTypes.Subject] = account.Id.Value.ToString(),
            [IamClaimTypes.Role] = account.Role.ToString(),
            [IamClaimTypes.SessionId] = sessionId.Value.ToString(),
        };
        if (account.EstablishmentId is { } establishmentId)
        {
            claims[IamClaimTypes.EstablishmentId] = establishmentId.Value.ToString();
        }

        if (account.PatientId is { } patientId)
        {
            claims[IamClaimTypes.PatientId] = patientId.ToString();
        }

        return Issue(claims, TimeSpan.FromMinutes(_options.AccessTokenMinutes));
    }

    public IssuedAccessToken IssueForService(string clientId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        var claims = new Dictionary<string, object>
        {
            [IamClaimTypes.Subject] = clientId,
            [IamClaimTypes.Role] = ServiceRoles.Service,
        };
        return Issue(claims, TimeSpan.FromMinutes(_options.ServiceTokenMinutes));
    }

    private IssuedAccessToken Issue(Dictionary<string, object> claims, TimeSpan lifetime)
    {
        claims[JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(lifetime),
            Claims = claims,
            SigningCredentials = keyProvider.SigningCredentials,
        });
        return new IssuedAccessToken(token, (int)lifetime.TotalSeconds);
    }
}
