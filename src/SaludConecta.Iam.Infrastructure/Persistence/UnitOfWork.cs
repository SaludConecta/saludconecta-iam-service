using SaludConecta.Iam.Application.Abstractions;

namespace SaludConecta.Iam.Infrastructure.Persistence;

internal sealed class UnitOfWork(IamDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
