using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.Internal;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class VerifyCredentialsCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<ISecretHasher> _hasher = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UserAccount _professional = AccountFactory.Professional();
    private readonly VerifyCredentialsCommandHandler _handler;

    public VerifyCredentialsCommandHandlerTests()
    {
        _accounts.Setup(a => a.GetByIdAsync(_professional.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_professional);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((_, password) => password == "Demo1234!");
        _handler = new VerifyCredentialsCommandHandler(_accounts.Object, _hasher.Object, _unitOfWork.Object, new FakeTimeProvider(AccountFactory.Now));
    }

    private Task<bool> VerifyAsync(string password) =>
        _handler.HandleAsync(new VerifyCredentialsCommand(_professional.Id.Value, password), CancellationToken.None);

    [Fact]
    public async Task Should_ReturnTrue_When_PasswordIsCorrect()
    {
        Assert.True(await VerifyAsync("Demo1234!"));
    }

    [Fact]
    public async Task Should_ReturnFalseAndCountFailedAttempt_When_PasswordIsWrong()
    {
        Assert.False(await VerifyAsync("mala"));

        Assert.Equal(1, _professional.FailedSignInAttempts);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_LockAccount_When_ThirdVerificationFails()
    {
        await VerifyAsync("mala");
        await VerifyAsync("mala");

        await Assert.ThrowsAsync<AccountLockedException>(() => VerifyAsync("mala"));
        await Assert.ThrowsAsync<AccountLockedException>(() => VerifyAsync("Demo1234!"));
    }

    [Fact]
    public async Task Should_ReturnFalse_When_AccountIsUnknownOrInactive()
    {
        Assert.False(await _handler.HandleAsync(new VerifyCredentialsCommand(Guid.NewGuid(), "Demo1234!"), CancellationToken.None));

        _professional.Deactivate("Cese", AccountFactory.Now);
        Assert.False(await VerifyAsync("Demo1234!"));
    }
}
