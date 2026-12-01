using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Domain.Model;

/// <summary>Sign-in session. Only the hash of the (rotating) refresh token is stored.</summary>
public sealed class UserSession
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    private UserSession()
    {
        // Required by EF Core.
    }

    public SessionId Id { get; private set; }

    public AccountId AccountId { get; private set; }

    public string RefreshTokenHash { get; private set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? LastRefreshedAt { get; private set; }

    public SessionStatus Status { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public static UserSession Start(AccountId accountId, string refreshTokenHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshTokenHash);
        return new UserSession
        {
            Id = SessionId.New(),
            AccountId = accountId,
            RefreshTokenHash = refreshTokenHash,
            IssuedAt = now,
            ExpiresAt = now.Add(Lifetime),
            Status = SessionStatus.ACTIVE,
        };
    }

    public bool IsActiveAt(DateTimeOffset now) => Status == SessionStatus.ACTIVE && ExpiresAt > now;

    /// <summary>Replaces the refresh token; the previous one stops being valid.</summary>
    public void RotateRefreshToken(string newRefreshTokenHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newRefreshTokenHash);
        if (!IsActiveAt(now))
        {
            throw new BusinessRuleViolationException("La sesión no está activa.");
        }

        RefreshTokenHash = newRefreshTokenHash;
        LastRefreshedAt = now;
    }

    public void Revoke(DateTimeOffset now)
    {
        if (Status == SessionStatus.ACTIVE)
        {
            Status = SessionStatus.REVOKED;
            RevokedAt = now;
        }
    }

    public void MarkExpiredIfDue(DateTimeOffset now)
    {
        if (Status == SessionStatus.ACTIVE && ExpiresAt <= now)
        {
            Status = SessionStatus.EXPIRED;
        }
    }
}
