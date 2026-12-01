namespace SaludConecta.Iam.Application.Sessions;

/// <summary>Result of sign-in, refresh and service token issuance (TokenResponse in the contract).</summary>
public sealed record TokenResult(string AccessToken, int ExpiresIn, string RefreshToken, string Role);

public static class ServiceRoles
{
    /// <summary>Role claim of client-credentials tokens used on /internal/v1.</summary>
    public const string Service = "SERVICE";
}
