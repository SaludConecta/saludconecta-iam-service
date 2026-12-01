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

public sealed class SignInCommandHandlerTests
{
    private const string CorrectPassword = "Demo1234!";
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IUserSessionRepository> _sessions = new();
    private readonly Mock<ISecretHasher> _hasher = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _time = new(AccountFactory.Now);
    private readonly UserAccount _account = AccountFactory.Patient();
    private readonly SignInCommandHandler _handler;

    public SignInCommandHandlerTests()
    {
        _accounts.Setup(a => a.GetByEmailAsync(Email.Create("rosa@demo.pe"), It.IsAny<CancellationToken>())).ReturnsAsync(_account);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((_, password) => password == CorrectPassword);
        _handler = new SignInCommandHandler(
            _accounts.Object,
            _sessions.Object,
            _hasher.Object,
            SessionTestDoubles.TokenIssuer().Object,
            SessionTestDoubles.RefreshTokens().Object,
            _unitOfWork.Object,
            _time);
    }

    private Task<TokenResult> SignInAsync(string password, string email = "rosa@demo.pe") =>
        _handler.HandleAsync(new SignInCommand(email, password), CancellationToken.None);

    [Fact]
    public async Task Should_ReturnTokensWithRoleAndStartSession_When_CredentialsAreValid()
    {
        UserSession? started = null;
        _sessions.Setup(s => s.Add(It.IsAny<UserSession>())).Callback<UserSession>(session => started = session);

        var result = await SignInAsync(CorrectPassword);

        Assert.Equal("access-jwt", result.AccessToken);
        Assert.Equal("refresh-1", result.RefreshToken);
        Assert.Equal("PATIENT", result.Role);
        Assert.NotNull(started);
        Assert.Equal("hash-1", started.RefreshTokenHash);
        Assert.Equal(_account.Id, started.AccountId);
    }

    [Fact]
    public async Task Should_RejectAndCountAttempt_When_PasswordIsWrong()
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync("incorrecta"));

        Assert.Equal(1, _account.FailedSignInAttempts);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _sessions.Verify(s => s.Add(It.IsAny<UserSession>()), Times.Never);
    }

    [Fact]
    public async Task Should_LockAccount_When_PasswordIsWrongThreeTimesInARow()
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync("mala-1"));
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync("mala-2"));

        var locked = await Assert.ThrowsAsync<AccountLockedException>(() => SignInAsync("mala-3"));

        Assert.Equal(AccountStatus.LOCKED, _account.Status);
        Assert.Equal(AccountFactory.Now.AddMinutes(15), locked.LockedUntil);
    }

    [Fact]
    public async Task Should_RejectCorrectPassword_When_AccountIsLocked()
    {
        for (var i = 0; i < 3; i++)
        {
            await Assert.ThrowsAnyAsync<Exception>(() => SignInAsync("mala"));
        }

        _time.Advance(TimeSpan.FromMinutes(14));

        await Assert.ThrowsAsync<AccountLockedException>(() => SignInAsync(CorrectPassword));
        _sessions.Verify(s => s.Add(It.IsAny<UserSession>()), Times.Never);
    }

    [Fact]
    public async Task Should_AllowSignIn_When_LockHasExpired()
    {
        for (var i = 0; i < 3; i++)
        {
            await Assert.ThrowsAnyAsync<Exception>(() => SignInAsync("mala"));
        }

        _time.Advance(TimeSpan.FromMinutes(15));
        var result = await SignInAsync(CorrectPassword);

        Assert.Equal("PATIENT", result.Role);
        Assert.Equal(AccountStatus.ACTIVE, _account.Status);
        Assert.Equal(0, _account.FailedSignInAttempts);
    }

    [Fact]
    public async Task Should_RejectGenerically_When_EmailIsUnknown()
    {
        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync(CorrectPassword, "nadie@demo.pe"));

        Assert.Equal("Correo o contraseña incorrectos.", exception.Message);
    }

    [Fact]
    public async Task Should_Reject_When_AccountIsInactive()
    {
        var professional = AccountFactory.Professional(email: "inactivo@demo.pe");
        professional.Deactivate("Cese", AccountFactory.Now);
        _accounts.Setup(a => a.GetByEmailAsync(Email.Create("inactivo@demo.pe"), It.IsAny<CancellationToken>())).ReturnsAsync(professional);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync(CorrectPassword, "inactivo@demo.pe"));
    }

    [Fact]
    public async Task Should_ReturnValidationError_When_EmailIsMalformed()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => SignInAsync(CorrectPassword, "no-es-correo"));

        Assert.Contains("email", exception.Errors.Keys);
    }
}
