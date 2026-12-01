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

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class RegisterPatientCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IPatientIdentityRepository> _identities = new();
    private readonly Mock<ISecretHasher> _hasher = new();
    private readonly Mock<IIntegrationEventOutbox> _outbox = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly RegisterPatientCommandHandler _handler;

    public RegisterPatientCommandHandlerTests()
    {
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _handler = new RegisterPatientCommandHandler(
            _accounts.Object, _identities.Object, _hasher.Object, _outbox.Object, _unitOfWork.Object, new FakeTimeProvider());
    }

    private static RegisterPatientCommand ValidCommand(string document = "70000001", string email = "rosa@demo.pe") =>
        new("DNI", document, "Rosa", "Huamán", email, null, "Segura123!");

    [Fact]
    public async Task Should_CreatePatientAccountAndIdentity_When_DataIsValid()
    {
        UserAccount? saved = null;
        _accounts.Setup(a => a.Add(It.IsAny<UserAccount>())).Callback<UserAccount>(account => saved = account);

        var result = await _handler.HandleAsync(ValidCommand(), CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal(UserRole.PATIENT, saved.Role);
        Assert.Equal("hashed", saved.PasswordHash);
        Assert.Equal(saved.Id.Value, result.AccountId);
        Assert.NotNull(result.PatientId);
        Assert.Equal(saved.PatientId, result.PatientId);
        _identities.Verify(i => i.Add(It.Is<PatientIdentity>(p => p.PatientId == result.PatientId)), Times.Once);
        _outbox.Verify(o => o.Enqueue(It.Is<PatientRegisteredEvent>(e =>
            e.AccountId == result.AccountId && e.PatientId == result.PatientId)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_LinkExistingPatientId_When_DocumentBelongsToKnownPatientWithoutAccount()
    {
        var knownPatientId = Guid.NewGuid();
        var identity = PatientIdentity.Create(
            knownPatientId, DocumentNumber.Create(DocumentType.DNI, "70000003"), "Jorge", "Quispe", new DateOnly(1959, 11, 23), DateTimeOffset.UtcNow);
        _identities.Setup(i => i.GetByDocumentAsync(identity.Document, It.IsAny<CancellationToken>())).ReturnsAsync(identity);

        var result = await _handler.HandleAsync(ValidCommand("70000003", "jorge@demo.pe"), CancellationToken.None);

        Assert.Equal(knownPatientId, result.PatientId);
        _identities.Verify(i => i.Add(It.IsAny<PatientIdentity>()), Times.Never);
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_DocumentIsAlreadyRegistered()
    {
        _accounts.Setup(a => a.ExistsByDocumentAsync(It.IsAny<DocumentNumber>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

        Assert.Equal("El documento ya está registrado.", exception.Message);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _outbox.Verify(o => o.Enqueue(It.IsAny<IIntegrationEvent>()), Times.Never);
    }

    [Fact]
    public async Task Should_RejectAsConflict_When_EmailIsAlreadyRegistered()
    {
        _accounts.Setup(a => a.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => _handler.HandleAsync(ValidCommand(), CancellationToken.None));

        Assert.Equal("El correo ya está registrado.", exception.Message);
    }

    [Fact]
    public async Task Should_RejectWithDniMessage_When_DniHasInvalidFormat()
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _handler.HandleAsync(ValidCommand("12345"), CancellationToken.None));

        Assert.Equal(["Ingrese los 8 dígitos de su DNI"], exception.Errors["documentNumber"]);
    }

    [Fact]
    public async Task Should_ReportEveryInvalidField_When_SeveralFieldsAreInvalid()
    {
        var command = new RegisterPatientCommand("XX", "1", "Rosa", "Huamán", "no-es-correo", null, "corta");

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => _handler.HandleAsync(command, CancellationToken.None));

        Assert.Contains("documentType", exception.Errors.Keys);
        Assert.Contains("email", exception.Errors.Keys);
        Assert.Contains("password", exception.Errors.Keys);
    }
}
