using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.IntegrationEvents;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class RegisterProfessionalCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IEstablishmentRepository> _establishments = new();
    private readonly Mock<ISecretHasher> _hasher = new();
    private readonly Mock<IIntegrationEventOutbox> _outbox = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RegisterProfessionalCommandHandler _handler;

    public RegisterProfessionalCommandHandlerTests()
    {
        _establishments.Setup(e => e.GetByIdAsync(AccountFactory.SantaRosa, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Establishment.Create(AccountFactory.SantaRosa, "C.S. Santa Rosa", "I-3", "Comas"));
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(secret => "hash:" + secret);
        _handler = new RegisterProfessionalCommandHandler(
            _accounts.Object, _establishments.Object, _hasher.Object, _outbox.Object, _unitOfWork.Object, new FakeTimeProvider());
    }

    private const string DefaultPassword = "Temporal123";

    private static RegisterProfessionalCommand Command(
        string profession = "NURSE",
        Guid? establishmentId = null,
        string? temporaryPassword = DefaultPassword) =>
        new("DNI", "40000099", "Carla", "Ríos", "carla@demo.pe", profession, establishmentId ?? AccountFactory.SantaRosa.Value, temporaryPassword);

    [Fact]
    public async Task Should_CreateProfessionalLinkedToEstablishment_When_DataIsValid()
    {
        UserAccount? saved = null;
        _accounts.Setup(a => a.Add(It.IsAny<UserAccount>())).Callback<UserAccount>(account => saved = account);

        var result = await _handler.HandleAsync(Command(), CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal(UserRole.PROFESSIONAL, saved.Role);
        Assert.Equal(Profession.NURSE, saved.Profession);
        Assert.Equal(AccountFactory.SantaRosa, saved.EstablishmentId);
        Assert.Equal("hash:Temporal123", saved.PasswordHash);
        Assert.Null(result.PatientId);
        _outbox.Verify(o => o.Enqueue(It.Is<ProfessionalRegisteredEvent>(e =>
            e.AccountId == result.AccountId && e.EstablishmentId == AccountFactory.SantaRosa.Value)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("corta")]
    public async Task Should_RejectAsValidation_When_TemporaryPasswordIsMissingOrTooShort(string? temporaryPassword)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(Command(temporaryPassword: temporaryPassword), CancellationToken.None));

        Assert.Contains("temporaryPassword", exception.Errors.Keys);
        _accounts.Verify(a => a.Add(It.IsAny<UserAccount>()), Times.Never);
    }

    [Fact]
    public async Task Should_RejectAsValidation_When_EstablishmentIsNotInTheNetwork()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(Command(establishmentId: Guid.NewGuid()), CancellationToken.None));

        Assert.Contains("establishmentId", exception.Errors.Keys);
    }

    [Fact]
    public async Task Should_RejectAsValidation_When_ProfessionIsUnknown()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(Command(profession: "SURGEON"), CancellationToken.None));

        Assert.Contains("profession", exception.Errors.Keys);
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_DocumentIsAlreadyRegistered()
    {
        _accounts.Setup(a => a.ExistsByDocumentAsync(It.IsAny<DocumentNumber>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _handler.HandleAsync(Command(), CancellationToken.None));
        _outbox.Verify(o => o.Enqueue(It.IsAny<IIntegrationEvent>()), Times.Never);
    }
}
