using Microsoft.AspNetCore.Identity;
using SaludConecta.Iam.Application.Abstractions;

namespace SaludConecta.Iam.Infrastructure.Security;

/// <summary>PBKDF2 hashing via ASP.NET Core Identity's <see cref="PasswordHasher{TUser}"/>.</summary>
internal sealed class SecretHasher : ISecretHasher
{
    private static readonly object HashOwner = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string secret)
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);
        return _hasher.HashPassword(HashOwner, secret);
    }

    public bool Verify(string hash, string secret)
    {
        if (string.IsNullOrEmpty(hash) || string.IsNullOrEmpty(secret))
        {
            return false;
        }

        return _hasher.VerifyHashedPassword(HashOwner, hash, secret) != PasswordVerificationResult.Failed;
    }
}
