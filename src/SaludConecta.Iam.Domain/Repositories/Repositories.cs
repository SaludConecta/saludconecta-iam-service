using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Domain.Repositories;

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByIdAsync(AccountId id, CancellationToken cancellationToken);

    Task<UserAccount?> GetByEmailAsync(Email email, CancellationToken cancellationToken);

    Task<UserAccount?> GetByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken);

    Task<UserAccount?> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken);

    Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken);

    Task<bool> ExistsByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken);

    Task<(IReadOnlyList<UserAccount> Items, int Total)> SearchProfessionalsAsync(
        ProfessionalSearchCriteria criteria,
        CancellationToken cancellationToken);

    void Add(UserAccount account);
}

/// <summary>Filters for the professional accounts list. <see cref="Page"/> is 1-based.</summary>
public sealed record ProfessionalSearchCriteria(
    string? DocumentNumber,
    EstablishmentId? EstablishmentId,
    Profession? Profession,
    AccountStatus? Status,
    int Page,
    int Size);

public interface IUserSessionRepository
{
    Task<UserSession?> GetByIdAsync(SessionId id, CancellationToken cancellationToken);

    Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserSession>> ListActiveByAccountAsync(AccountId accountId, CancellationToken cancellationToken);

    void Add(UserSession session);
}

public interface IEstablishmentRepository
{
    Task<Establishment?> GetByIdAsync(EstablishmentId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Establishment>> ListAsync(CancellationToken cancellationToken);

    void Add(Establishment establishment);
}

public interface IPatientIdentityRepository
{
    Task<PatientIdentity?> GetByIdAsync(Guid patientId, CancellationToken cancellationToken);

    Task<PatientIdentity?> GetByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken);

    void Add(PatientIdentity identity);
}

public interface IServiceClientRepository
{
    Task<ServiceClient?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken);

    void Add(ServiceClient client);
}
