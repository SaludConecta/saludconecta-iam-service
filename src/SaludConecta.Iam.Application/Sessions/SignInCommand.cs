using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Sessions;

public sealed record SignInCommand(string? Email, string? Password);

/// <summary>
/// US002: sign-in with e-mail and password. After 3 consecutive failures the account is locked for 15 minutes;
/// while locked, even the correct password is rejected.
/// </summary>
public sealed class SignInCommandHandler(
    IUserAccountRepository accounts,
    IUserSessionRepository sessions,
    ISecretHasher secretHasher,
    IAccessTokenIssuer tokenIssuer,
    IRefreshTokenGenerator refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SignInCommand, TokenResult>
{
    public async Task<TokenResult> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var email = errors.Capture(() => Email.Create(command.Email));
        if (string.IsNullOrEmpty(command.Password))
        {
            errors.Add("password", "Ingrese su contraseña");
        }

        errors.ThrowIfAny();

        var now = timeProvider.GetUtcNow();
        var account = await accounts.GetByEmailAsync(email!, cancellationToken);
        if (account is null || account.IsInactive)
        {
            throw new AuthenticationFailedException(SessionMessages.InvalidCredentials);
        }

        if (account.IsLockedAt(now))
        {
            throw new AccountLockedException(account.LockedUntil!.Value);
        }

        if (!secretHasher.Verify(account.PasswordHash, command.Password!))
        {
            account.RecordFailedSignIn(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            if (account.IsLockedAt(now))
            {
                throw new AccountLockedException(account.LockedUntil!.Value);
            }

            throw new AuthenticationFailedException(SessionMessages.InvalidCredentials);
        }

        account.RecordSuccessfulSignIn(now);
        var refreshToken = refreshTokens.Generate();
        var session = UserSession.Start(account.Id, refreshToken.Hash, now);
        sessions.Add(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = tokenIssuer.IssueForAccount(account, session.Id);
        return new TokenResult(accessToken.Token, accessToken.ExpiresInSeconds, refreshToken.Value, account.Role.ToString());
    }
}

internal static class SessionMessages
{
    public const string InvalidCredentials = "Correo o contraseña incorrectos.";
    public const string SessionExpired = "La sesión no es válida o expiró. Inicie sesión nuevamente.";
}
