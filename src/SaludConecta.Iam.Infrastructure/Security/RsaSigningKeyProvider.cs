using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace SaludConecta.Iam.Infrastructure.Security;

/// <summary>
/// Loads the RSA key used to sign JWTs. The key id (kid) is the RFC 7638 thumbprint of the public key.
/// </summary>
public sealed class RsaSigningKeyProvider : IDisposable
{
    private const int KeySizeInBits = 2048;
    private readonly RSA _rsa;

    public RsaSigningKeyProvider(IOptions<JwtOptions> options, IHostEnvironment environment, ILogger<RsaSigningKeyProvider> logger)
    {
        _rsa = RSA.Create();
        var jwtOptions = options.Value;

        if (!string.IsNullOrWhiteSpace(jwtOptions.SigningKeyPem))
        {
            _rsa.ImportFromPem(jwtOptions.SigningKeyPem);
        }
        else
        {
            var path = Path.IsPathRooted(jwtOptions.SigningKeyPath)
                ? jwtOptions.SigningKeyPath
                : Path.Combine(environment.ContentRootPath, jwtOptions.SigningKeyPath);

            if (File.Exists(path))
            {
                _rsa.ImportFromPem(File.ReadAllText(path));
            }
            else if (jwtOptions.GenerateSigningKeyIfMissing)
            {
                _rsa.KeySize = KeySizeInBits;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, _rsa.ExportPkcs8PrivateKeyPem());
                logger.LogWarning("Generated a new local JWT signing key at {Path}. Never use this in production.", path);
            }
            else
            {
                throw new InvalidOperationException(
                    "No JWT signing key configured. Set Auth:SigningKeyPem or Auth:SigningKeyPath.");
            }
        }

        var publicKey = new RsaSecurityKey(_rsa.ExportParameters(includePrivateParameters: false));
        KeyId = Base64UrlEncoder.Encode(publicKey.ComputeJwkThumbprint());
        SigningKey = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        ValidationKey = new RsaSecurityKey(_rsa.ExportParameters(includePrivateParameters: false)) { KeyId = KeyId };
        SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256);
    }

    public string KeyId { get; }

    public RsaSecurityKey SigningKey { get; }

    /// <summary>Public key only, for local token validation.</summary>
    public RsaSecurityKey ValidationKey { get; }

    public SigningCredentials SigningCredentials { get; }

    /// <summary>Public JWK as published in /.well-known/jwks.json.</summary>
    public PublicJsonWebKey GetPublicJwk()
    {
        var parameters = _rsa.ExportParameters(includePrivateParameters: false);
        return new PublicJsonWebKey(
            "RSA",
            "sig",
            SecurityAlgorithms.RsaSha256,
            KeyId,
            Base64UrlEncoder.Encode(parameters.Modulus),
            Base64UrlEncoder.Encode(parameters.Exponent));
    }

    public void Dispose() => _rsa.Dispose();
}

public sealed record PublicJsonWebKey(string Kty, string Use, string Alg, string Kid, string N, string E);
