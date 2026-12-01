using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.Internal;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class InternalUserQueryHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IPatientIdentityRepository> _identities = new();
    private readonly Mock<IEstablishmentRepository> _establishments = new();
    private readonly FakeTimeProvider _time = new(AccountFactory.Now);
    private readonly PatientIdentity _withoutAccount = PatientIdentity.Create(
        Guid.NewGuid(), DocumentNumber.Create(DocumentType.DNI, "70000003"), "Jorge", "Quispe", new DateOnly(1959, 11, 23), AccountFactory.Now);

    public InternalUserQueryHandlerTests()
    {
        _identities.Setup(i => i.GetByIdAsync(_withoutAccount.PatientId, It.IsAny<CancellationToken>())).ReturnsAsync(_withoutAccount);
        _identities.Setup(i => i.GetByDocumentAsync(_withoutAccount.Document, It.IsAny<CancellationToken>())).ReturnsAsync(_withoutAccount);
        _establishments.Setup(e => e.GetByIdAsync(AccountFactory.SantaRosa, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Establishment.Create(AccountFactory.SantaRosa, "C.S. Santa Rosa", "I-3", "Comas"));
    }

    [Fact]
    public async Task Should_HideDocument_When_UserIsProfessional()
    {
        var professional = AccountFactory.Professional();
        _accounts.Setup(a => a.GetByIdAsync(professional.Id, It.IsAny<CancellationToken>())).ReturnsAsync(professional);
        var handler = new GetInternalUserQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        var view = await handler.HandleAsync(new GetInternalUserQuery(professional.Id.Value), CancellationToken.None);

        Assert.Equal("PROFESSIONAL", view.Role);
        Assert.Equal("Luis Mendoza", view.FullName);
        Assert.Equal("C.S. Santa Rosa", view.Establishment?.Name);
        Assert.Null(view.DocumentNumber);
        Assert.Null(view.DocumentType);
        Assert.True(view.HasAccount);
        Assert.Equal("ACTIVE", view.Status);
    }

    [Fact]
    public async Task Should_IncludeDocument_When_UserIsPatient()
    {
        var patient = AccountFactory.Patient();
        _accounts.Setup(a => a.GetByIdAsync(patient.Id, It.IsAny<CancellationToken>())).ReturnsAsync(patient);
        var handler = new GetInternalUserQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        var view = await handler.HandleAsync(new GetInternalUserQuery(patient.Id.Value), CancellationToken.None);

        Assert.Equal("DNI", view.DocumentType);
        Assert.Equal("70000001", view.DocumentNumber);
        Assert.Equal(patient.PatientId, view.PatientId);
    }

    [Fact]
    public async Task Should_ResolveKnownPatientWithoutAccount_When_UserIdIsAPatientId()
    {
        var handler = new GetInternalUserQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        var view = await handler.HandleAsync(new GetInternalUserQuery(_withoutAccount.PatientId), CancellationToken.None);

        Assert.False(view.HasAccount);
        Assert.Equal(_withoutAccount.PatientId, view.UserId);
        Assert.Equal(new DateOnly(1959, 11, 23), view.BirthDate);
        Assert.Null(view.Status);
    }

    [Fact]
    public async Task Should_ResolveOwnerAccount_When_UserIdIsThePatientIdOfAPatientWithAccount()
    {
        var patient = AccountFactory.Patient();
        var patientId = patient.PatientId!.Value;
        var identity = PatientIdentity.Create(
            patientId, patient.Document, "Rosa", "Huamán", new DateOnly(1974, 3, 15), AccountFactory.Now);
        _identities.Setup(i => i.GetByIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(identity);
        _accounts.Setup(a => a.GetByPatientIdAsync(patientId, It.IsAny<CancellationToken>())).ReturnsAsync(patient);
        var handler = new GetInternalUserQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        var view = await handler.HandleAsync(new GetInternalUserQuery(patientId), CancellationToken.None);

        Assert.Equal(patient.Id.Value, view.UserId);
        Assert.Equal(patientId, view.PatientId);
        Assert.Equal("DNI", view.DocumentType);
        Assert.Equal("70000001", view.DocumentNumber);
        Assert.Equal(new DateOnly(1974, 3, 15), view.BirthDate);
        Assert.True(view.HasAccount);
    }

    [Fact]
    public async Task Should_ThrowNotFound_When_UserIsUnknown()
    {
        var handler = new GetInternalUserQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(new GetInternalUserQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Should_ReportHasAccountFalse_When_ResolvingPatientWithoutAccountByDocument()
    {
        var handler = new ResolvePatientByDocumentQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        var view = await handler.HandleAsync(new ResolvePatientByDocumentQuery("DNI", "70000003"), CancellationToken.None);

        Assert.False(view.HasAccount);
        Assert.Equal("Jorge Quispe", view.FullName);
    }

    [Fact]
    public async Task Should_RejectAsValidation_When_DocumentTypeIsUnknown()
    {
        var handler = new ResolvePatientByDocumentQueryHandler(_accounts.Object, _identities.Object, _establishments.Object, _time);

        await Assert.ThrowsAsync<RequestValidationException>(() =>
            handler.HandleAsync(new ResolvePatientByDocumentQuery("RUC", "70000003"), CancellationToken.None));
    }
}
