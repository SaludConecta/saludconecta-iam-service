using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Abstractions;

/// <summary>A signed access token and its lifetime in seconds.</summary>
public sealed record IssuedAccessToken(string Token, int ExpiresInSeconds);

/// <summary>Issues RS256 JWTs (issuer saludconecta-iam, audience saludconecta-api).</summary>
public interface IAccessTokenIssuer
{
    /// <summary>Claims: sub, role, sid and establishmentId (professional/admin) or patientId (patient).</summary>
    IssuedAccessToken IssueForAccount(UserAccount account, SessionId sessionId);

    /// <summary>Client credentials token: sub = clientId, role = SERVICE.</summary>
    IssuedAccessToken IssueForService(string clientId);
}

/// <summary>An opaque refresh token; only <see cref="Hash"/> is persisted.</summary>
public sealed record GeneratedRefreshToken(string Value, string Hash);

public interface IRefreshTokenGenerator
{
    GeneratedRefreshToken Generate();

    string Hash(string refreshToken);
}
