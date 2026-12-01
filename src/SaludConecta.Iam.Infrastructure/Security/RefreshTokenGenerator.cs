using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SaludConecta.Iam.Application.Abstractions;

namespace SaludConecta.Iam.Infrastructure.Security;

/// <summary>256-bit random opaque refresh tokens; stored as SHA-256 (hex).</summary>
internal sealed class RefreshTokenGenerator : IRefreshTokenGenerator
{
    public GeneratedRefreshToken Generate()
    {
        var value = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        return new GeneratedRefreshToken(value, Hash(value));
    }

    public string Hash(string refreshToken)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }
}
