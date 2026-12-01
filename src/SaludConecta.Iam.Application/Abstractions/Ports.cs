using SaludConecta.Iam.Application.IntegrationEvents;

namespace SaludConecta.Iam.Application.Abstractions;

/// <summary>Commits every change of the current use case in a single transaction (including the outbox).</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Stores integration events in the outbox, in the same transaction as the state change.</summary>
public interface IIntegrationEventOutbox
{
    void Enqueue(IIntegrationEvent integrationEvent);
}

/// <summary>One-way hashing of secrets (passwords and client secrets). PBKDF2 through ASP.NET Core Identity.</summary>
public interface ISecretHasher
{
    string Hash(string secret);

    bool Verify(string hash, string secret);
}
