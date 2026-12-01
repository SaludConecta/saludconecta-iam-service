using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.Application.Internal;

public sealed record ResolvePatientByDocumentQuery(string? DocumentType, string? DocumentNumber);

/// <summary>US015 (internal): resolves a known patient by document, with or without app account (hasAccount).</summary>
public sealed class ResolvePatientByDocumentQueryHandler(
    IUserAccountRepository accounts,
    IPatientIdentityRepository identities,
    IEstablishmentRepository establishments,
    TimeProvider timeProvider) : IQueryHandler<ResolvePatientByDocumentQuery, InternalUserView>
{
    public async Task<InternalUserView> HandleAsync(ResolvePatientByDocumentQuery query, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        var document = DocumentInput.Parse(query.DocumentType, query.DocumentNumber, errors);
        errors.ThrowIfAny();

        var identity = await identities.GetByDocumentAsync(document!, cancellationToken)
                       ?? throw new NotFoundException("No se encontró un paciente con ese documento.");

        return await accounts.GetByPatientIdAsync(identity.PatientId, cancellationToken) is { } account
            ? await InternalUserAssembler.FromAccountAsync(account, identities, establishments, timeProvider.GetUtcNow(), cancellationToken)
            : InternalUserAssembler.FromIdentity(identity);
    }
}
