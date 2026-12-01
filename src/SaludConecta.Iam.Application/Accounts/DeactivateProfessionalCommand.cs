using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.IntegrationEvents;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

public sealed record DeactivateProfessionalCommand(AccountId AccountId, string? Reason);

/// <summary>
/// US005: the account becomes INACTIVE, every active session is revoked and ProfessionalDeactivatedEvent
/// is published so Consent &amp; Traceability stops authorizing the professional without waiting for the JWT to expire.
/// </summary>
public sealed class DeactivateProfessionalCommandHandler(
    IUserAccountRepository accounts,
    IUserSessionRepository sessions,
    IEstablishmentRepository establishments,
    IIntegrationEventOutbox outbox,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeactivateProfessionalCommand, ProfessionalAccountView>
{
    public async Task<ProfessionalAccountView> HandleAsync(DeactivateProfessionalCommand command, CancellationToken cancellationToken)
    {
        var account = await ProfessionalLookup.GetRequiredAsync(accounts, command.AccountId, cancellationToken);
        var now = timeProvider.GetUtcNow();

        account.Deactivate(command.Reason, now);
        foreach (var session in await sessions.ListActiveByAccountAsync(account.Id, cancellationToken))
        {
            session.Revoke(now);
        }

        outbox.Enqueue(new ProfessionalDeactivatedEvent(account.Id.Value, account.EstablishmentId!.Value.Value, now));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await ProfessionalLookup.ToViewAsync(account, establishments, now, cancellationToken);
    }
}
