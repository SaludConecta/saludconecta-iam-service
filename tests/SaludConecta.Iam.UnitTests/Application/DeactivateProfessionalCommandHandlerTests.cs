using Microsoft.Extensions.Time.Testing;
using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.IntegrationEvents;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.UnitTests.Domain;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class DeactivateProfessionalCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IUserSessionRepository> _sessions = new();
    private readonly Mock<IEstablishmentRepository> _establishments = new();
    private readonly Mock<IIntegrationEventOutbox> _outbox = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _time = new(AccountFactory.Now);
    private readonly UserAccount _professional = AccountFactory.Professional();
    private readonly List<UserSession> _activeSessions;
    private readonly DeactivateProfessionalCommandHandler _handler;

    public DeactivateProfessionalCommandHandlerTests()
    {
        _activeSessions = [UserSession.Start(_professional.Id, "h1", AccountFactory.Now), UserSession.Start(_professional.Id, "h2", AccountFactory.Now)];
        _accounts.Setup(a => a.GetByIdAsync(_professional.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_professional);
        _sessions.Setup(s => s.ListActiveByAccountAsync(_professional.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_activeSessions);
        _establishments.Setup(e => e.GetByIdAsync(AccountFactory.SantaRosa, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Establishment.Create(AccountFactory.SantaRosa, "C.S. Santa Rosa", "I-3", "Comas"));
        _handler = new DeactivateProfessionalCommandHandler(
            _accounts.Object, _sessions.Object, _establishments.Object, _outbox.Object, _unitOfWork.Object, _time);
    }

    [Fact]
    public async Task Should_InactivateRevokeSessionsAndPublishEvent_When_AdminDeactivatesProfessional()
    {
        var view = await _handler.HandleAsync(new DeactivateProfessionalCommand(_professional.Id, "Cese de funciones"), CancellationToken.None);

        Assert.Equal("INACTIVE", view.Status);
        Assert.Equal("C.S. Santa Rosa", view.Establishment.Name);
        Assert.All(_activeSessions, session => Assert.Equal(SessionStatus.REVOKED, session.Status));
        _outbox.Verify(o => o.Enqueue(It.Is<ProfessionalDeactivatedEvent>(e =>
            e.AccountId == _professional.Id.Value
            && e.EstablishmentId == AccountFactory.SantaRosa.Value
            && e.DeactivatedAt == AccountFactory.Now)), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Should_ThrowNotFound_When_AccountIsNotAProfessional()
    {
        var patient = AccountFactory.Patient();
        _accounts.Setup(a => a.GetByIdAsync(patient.Id, It.IsAny<CancellationToken>())).ReturnsAsync(patient);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new DeactivateProfessionalCommand(patient.Id, "Motivo"), CancellationToken.None));
    }

    [Fact]
    public async Task Should_ThrowNotFound_When_AccountDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new DeactivateProfessionalCommand(AccountId.New(), "Motivo"), CancellationToken.None));
    }

    [Fact]
    public async Task Should_RejectAsConflictWithoutEvent_When_ProfessionalIsAlreadyInactive()
    {
        _professional.Deactivate("Antes", AccountFactory.Now);

        await Assert.ThrowsAsync<BusinessRuleViolationException>(() =>
            _handler.HandleAsync(new DeactivateProfessionalCommand(_professional.Id, "Otra vez"), CancellationToken.None));

        _outbox.Verify(o => o.Enqueue(It.IsAny<IIntegrationEvent>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
