using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.Application.Sessions;

public sealed record RefreshSessionCommand(string? RefreshToken);

/// <summary>US002/TS001: renews the access token and rotates the refresh token (the old one stops working).</summary>
public sealed class RefreshSessionCommandHandler(
    IUserAccountRepository accounts,
    IUserSessionRepository sessions,
    IAccessTokenIssuer tokenIssuer,
    IRefreshTokenGenerator refreshTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RefreshSessionCommand, TokenResult>
{
    public async Task<TokenResult> HandleAsync(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            throw new AuthenticationFailedException(SessionMessages.SessionExpired);
        }

        var now = timeProvider.GetUtcNow();
        var session = await sessions.GetByRefreshTokenHashAsync(refreshTokens.Hash(command.RefreshToken), cancellationToken);
        if (session is null)
        {
            throw new AuthenticationFailedException(SessionMessages.SessionExpired);
        }

        if (!session.IsActiveAt(now))
        {
            session.MarkExpiredIfDue(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationFailedException(SessionMessages.SessionExpired);
        }

        var account = await accounts.GetByIdAsync(session.AccountId, cancellationToken);
        if (account is null || account.IsInactive)
        {
            session.Revoke(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationFailedException(SessionMessages.SessionExpired);
        }

        var refreshToken = refreshTokens.Generate();
        session.RotateRefreshToken(refreshToken.Hash, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = tokenIssuer.IssueForAccount(account, session.Id);
        return new TokenResult(accessToken.Token, accessToken.ExpiresInSeconds, refreshToken.Value, account.Role.ToString());
    }
}
