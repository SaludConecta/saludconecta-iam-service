using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class RefreshAndSignOutCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IUserSessionRepository> _sessions = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _time = new(AccountFactory.Now);
    private readonly UserAccount _account = AccountFactory.Professional();
    private readonly UserSession _session;
    private readonly RefreshSessionCommandHandler _refresh;

    public RefreshAndSignOutCommandHandlerTests()
    {
        _session = UserSession.Start(_account.Id, "hash-of-current", AccountFactory.Now);
        _sessions.Setup(s => s.GetByRefreshTokenHashAsync("hash-of-current", It.IsAny<CancellationToken>())).ReturnsAsync(_session);
        _sessions.Setup(s => s.GetByIdAsync(_session.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_session);
        _accounts.Setup(a => a.GetByIdAsync(_account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_account);
        _refresh = new RefreshSessionCommandHandler(
            _accounts.Object,
            _sessions.Object,
            SessionTestDoubles.TokenIssuer().Object,
            SessionTestDoubles.RefreshTokens().Object,
            _unitOfWork.Object,
            _time);
    }

    [Fact]
    public async Task Should_RotateRefreshToken_When_SessionIsActive()
    {
        _time.Advance(TimeSpan.FromMinutes(9));

        var result = await _refresh.HandleAsync(new RefreshSessionCommand("current"), CancellationToken.None);

        Assert.Equal("refresh-1", result.RefreshToken);
        Assert.Equal("PROFESSIONAL", result.Role);
        Assert.Equal("hash-1", _session.RefreshTokenHash);
    }

    [Fact]
    public async Task Should_Reject_When_RefreshTokenIsUnknown()
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _refresh.HandleAsync(new RefreshSessionCommand("old-or-forged"), CancellationToken.None));
    }

    [Fact]
    public async Task Should_RejectAndMarkExpired_When_SessionIsOlderThanEightHours()
    {
        _time.Advance(TimeSpan.FromHours(8));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _refresh.HandleAsync(new RefreshSessionCommand("current"), CancellationToken.None));

        Assert.Equal(SessionStatus.EXPIRED, _session.Status);
    }

    [Fact]
    public async Task Should_RevokeSession_When_AccountWasDeactivated()
    {
        _account.Deactivate("Cese", AccountFactory.Now);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _refresh.HandleAsync(new RefreshSessionCommand("current"), CancellationToken.None));

        Assert.Equal(SessionStatus.REVOKED, _session.Status);
    }

    [Fact]
    public async Task Should_RevokeSession_When_OwnerSignsOut()
    {
        var handler = new SignOutCommandHandler(_sessions.Object, _unitOfWork.Object, _time);

        await handler.HandleAsync(new SignOutCommand(_account.Id, _session.Id), CancellationToken.None);

        Assert.Equal(SessionStatus.REVOKED, _session.Status);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_IgnoreSignOut_When_SessionBelongsToAnotherAccount()
    {
        var handler = new SignOutCommandHandler(_sessions.Object, _unitOfWork.Object, _time);

        await handler.HandleAsync(new SignOutCommand(AccountId.New(), _session.Id), CancellationToken.None);

        Assert.Equal(SessionStatus.ACTIVE, _session.Status);
    }
}
