using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.Profile;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class UpdateContactCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly UserAccount _account = AccountFactory.Patient(email: "rosa@demo.pe");
    private readonly UpdateContactCommandHandler _handler;

    public UpdateContactCommandHandlerTests()
    {
        _accounts.Setup(a => a.GetByIdAsync(_account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_account);
        _accounts.Setup(a => a.ExistsByEmailAsync(Email.Create("ocupado@demo.pe"), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _handler = new UpdateContactCommandHandler(_accounts.Object, new Mock<IEstablishmentRepository>().Object, _unitOfWork.Object, new FakeTimeProvider());
    }

    [Fact]
    public async Task Should_UpdateEmailAndPhone_When_BothAreValid()
    {
        var view = await _handler.HandleAsync(new UpdateContactCommand(_account.Id, "Nuevo@Demo.pe", true, "912345678"), CancellationToken.None);

        Assert.Equal("nuevo@demo.pe", view.Email);
        Assert.Equal("912345678", view.Phone);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_RejectAndKeepPreviousEmail_When_EmailBelongsToAnotherAccount()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _handler.HandleAsync(new UpdateContactCommand(_account.Id, "ocupado@demo.pe", false, null), CancellationToken.None));

        Assert.Equal("rosa@demo.pe", _account.Email.Value);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Should_KeepEmail_When_OnlyPhoneIsSent()
    {
        var view = await _handler.HandleAsync(new UpdateContactCommand(_account.Id, null, true, "912345678"), CancellationToken.None);

        Assert.Equal("rosa@demo.pe", view.Email);
        Assert.Equal("912345678", view.Phone);
    }

    [Fact]
    public async Task Should_ClearPhone_When_PhoneIsExplicitlyNull()
    {
        _account.ChangePhone("912345678", AccountFactory.Now);

        var view = await _handler.HandleAsync(new UpdateContactCommand(_account.Id, null, true, null), CancellationToken.None);

        Assert.Null(view.Phone);
    }

    [Fact]
    public async Task Should_NotCheckUniqueness_When_EmailIsUnchanged()
    {
        await _handler.HandleAsync(new UpdateContactCommand(_account.Id, "ROSA@demo.pe", false, null), CancellationToken.None);

        _accounts.Verify(a => a.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Should_RejectAsValidation_When_NothingIsSent()
    {
        await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(new UpdateContactCommand(_account.Id, null, false, null), CancellationToken.None));
    }

    [Fact]
    public async Task Should_RejectAsValidation_When_PhoneIsInvalid()
    {
        var exception = await Assert.ThrowsAsync<DomainValidationException>(() =>
            _handler.HandleAsync(new UpdateContactCommand(_account.Id, null, true, "abc"), CancellationToken.None));

        Assert.Equal("phone", exception.Field);
    }
}
