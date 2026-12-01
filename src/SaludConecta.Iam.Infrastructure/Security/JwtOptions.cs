namespace SaludConecta.Iam.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Auth";

    public string Issuer { get; set; } = "saludconecta-iam";

    public string Audience { get; set; } = "saludconecta-api";

    public int AccessTokenMinutes { get; set; } = 10;

    public int ServiceTokenMinutes { get; set; } = 10;

    /// <summary>PKCS#8 PEM of the RSA private key (production: injected from a secret store / KMS).</summary>
    public string? SigningKeyPem { get; set; }

    /// <summary>File holding the PEM key (relative to the content root).</summary>
    public string SigningKeyPath { get; set; } = "keys/iam-signing-key.pem";

    /// <summary>Development only: create and store a new key when none exists.</summary>
    public bool GenerateSigningKeyIfMissing { get; set; }
}
