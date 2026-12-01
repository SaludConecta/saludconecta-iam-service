using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Domain;

public sealed class UserSessionTests
{
    private static readonly DateTimeOffset Now = AccountFactory.Now;

    [Fact]
    public void Should_ExpireAfterEightHours_When_SessionStarts()
    {
        var session = UserSession.Start(AccountId.New(), "hash-1", Now);

        Assert.Equal(SessionStatus.ACTIVE, session.Status);
        Assert.Equal(Now.AddHours(8), session.ExpiresAt);
        Assert.True(session.IsActiveAt(Now.AddHours(7)));
        Assert.False(session.IsActiveAt(Now.AddHours(8)));
    }

    [Fact]
    public void Should_ReplaceHash_When_RefreshTokenRotates()
    {
        var session = UserSession.Start(AccountId.New(), "hash-1", Now);

        session.RotateRefreshToken("hash-2", Now.AddMinutes(10));

        Assert.Equal("hash-2", session.RefreshTokenHash);
        Assert.Equal(Now.AddMinutes(10), session.LastRefreshedAt);
    }

    [Fact]
    public void Should_RejectRotation_When_SessionIsRevoked()
    {
        var session = UserSession.Start(AccountId.New(), "hash-1", Now);
        session.Revoke(Now);

        Assert.Throws<BusinessRuleViolationException>(() => session.RotateRefreshToken("hash-2", Now));
    }

    [Fact]
    public void Should_KeepFirstRevocationDate_When_RevokedTwice()
    {
        var session = UserSession.Start(AccountId.New(), "hash-1", Now);

        session.Revoke(Now);
        session.Revoke(Now.AddMinutes(5));

        Assert.Equal(SessionStatus.REVOKED, session.Status);
        Assert.Equal(Now, session.RevokedAt);
    }
}
