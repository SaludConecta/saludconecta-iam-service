using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Sessions;

public sealed record SignOutCommand(AccountId AccountId, SessionId SessionId);

/// <summary>US002: revokes the current session (and so its refresh token). The session row is kept as history.</summary>
public sealed class SignOutCommandHandler(
    IUserSessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SignOutCommand, Unit>
{
    public async Task<Unit> HandleAsync(SignOutCommand command, CancellationToken cancellationToken)
    {
        var session = await sessions.GetByIdAsync(command.SessionId, cancellationToken);
        if (session is not null && session.AccountId == command.AccountId)
        {
            session.Revoke(timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
