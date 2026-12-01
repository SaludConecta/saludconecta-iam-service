using Microsoft.EntityFrameworkCore;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Infrastructure.Persistence.Repositories;

internal sealed class UserSessionRepository(IamDbContext dbContext) : IUserSessionRepository
{
    public Task<UserSession?> GetByIdAsync(SessionId id, CancellationToken cancellationToken) =>
        dbContext.UserSessions.FirstOrDefaultAsync(session => session.Id == id, cancellationToken);

    public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken) =>
        dbContext.UserSessions.FirstOrDefaultAsync(session => session.RefreshTokenHash == refreshTokenHash, cancellationToken);

    public async Task<IReadOnlyList<UserSession>> ListActiveByAccountAsync(AccountId accountId, CancellationToken cancellationToken) =>
        await dbContext.UserSessions
            .Where(session => session.AccountId == accountId && session.Status == SessionStatus.ACTIVE)
            .ToListAsync(cancellationToken);

    public void Add(UserSession session) => dbContext.UserSessions.Add(session);
}
