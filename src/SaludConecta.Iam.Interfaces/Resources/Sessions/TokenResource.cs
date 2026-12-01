namespace SaludConecta.Iam.Interfaces.Resources.Sessions;

/// <summary>TokenResponse (contract).</summary>
public sealed record TokenResource(string AccessToken, int ExpiresIn, string RefreshToken, string Role);

/// <summary>ServiceTokenResponse (contract).</summary>
public sealed record ServiceTokenResource(string AccessToken, int ExpiresIn, string Role);
