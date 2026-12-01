using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Sessions;

/// <summary>Is the session behind an access token (claim sid) still active?</summary>
public sealed record SessionStatusQuery(SessionId SessionId);

public sealed class SessionStatusQueryHandler(IUserSessionRepository sessions, TimeProvider timeProvider)
    : IQueryHandler<SessionStatusQuery, bool>
{
    public async Task<bool> HandleAsync(SessionStatusQuery query, CancellationToken cancellationToken)
    {
        var session = await sessions.GetByIdAsync(query.SessionId, cancellationToken);
        return session is not null && session.IsActiveAt(timeProvider.GetUtcNow());
    }
}
