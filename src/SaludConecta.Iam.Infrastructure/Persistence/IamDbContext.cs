using Microsoft.EntityFrameworkCore;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Infrastructure.Messaging;

namespace SaludConecta.Iam.Infrastructure.Persistence;

public sealed class IamDbContext(DbContextOptions<IamDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    public DbSet<Establishment> Establishments => Set<Establishment>();

    public DbSet<PatientIdentity> PatientIdentities => Set<PatientIdentity>();

    public DbSet<ServiceClient> ServiceClients => Set<ServiceClient>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IamDbContext).Assembly);
        modelBuilder.ApplySnakeCaseNames();
    }
}
