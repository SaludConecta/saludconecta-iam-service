using Microsoft.EntityFrameworkCore;
using Npgsql;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;

namespace SaludConecta.Iam.Infrastructure.Persistence;

internal sealed class UnitOfWork(IamDbContext dbContext) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Concurrent registration that slipped past the explicit uniqueness checks.
            throw new ConflictException("El documento o el correo ya están registrados.");
        }
    }
}
