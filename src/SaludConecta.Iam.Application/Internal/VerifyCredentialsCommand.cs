using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Internal;

public sealed record VerifyCredentialsCommand(Guid AccountId, string? Password);

/// <summary>
/// US035 (internal): re-authentication requested by Consent &amp; Traceability before an emergency access.
/// A wrong password counts as a failed sign-in attempt and can lock the account (423).
/// </summary>
public sealed class VerifyCredentialsCommandHandler(
    IUserAccountRepository accounts,
    ISecretHasher secretHasher,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<VerifyCredentialsCommand, bool>
{
    public async Task<bool> HandleAsync(VerifyCredentialsCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(new AccountId(command.AccountId), cancellationToken);
        if (account is null || account.IsInactive)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow();
        if (account.IsLockedAt(now))
        {
            throw new AccountLockedException(account.LockedUntil!.Value);
        }

        if (!string.IsNullOrEmpty(command.Password) && secretHasher.Verify(account.PasswordHash, command.Password))
        {
            account.RecordSuccessfulSignIn(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }

        account.RecordFailedSignIn(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (account.IsLockedAt(now))
        {
            throw new AccountLockedException(account.LockedUntil!.Value);
        }

        return false;
    }
}
