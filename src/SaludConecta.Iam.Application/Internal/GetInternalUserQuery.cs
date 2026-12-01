using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Internal;

public sealed record GetInternalUserQuery(Guid UserId);

/// <summary>
/// US027 (internal): name, role, establishment and (patients only) document of a user.
/// Falls back to the patient identity registry so patients without account (emergency access) resolve too.
/// </summary>
public sealed class GetInternalUserQueryHandler(
    IUserAccountRepository accounts,
    IPatientIdentityRepository identities,
    IEstablishmentRepository establishments,
    TimeProvider timeProvider) : IQueryHandler<GetInternalUserQuery, InternalUserView>
{
    public async Task<InternalUserView> HandleAsync(GetInternalUserQuery query, CancellationToken cancellationToken)
    {
        if (await accounts.GetByIdAsync(new AccountId(query.UserId), cancellationToken) is { } account)
        {
            return await InternalUserAssembler.FromAccountAsync(account, identities, establishments, timeProvider.GetUtcNow(), cancellationToken);
        }

        if (await identities.GetByIdAsync(query.UserId, cancellationToken) is { } identity)
        {
            return await accounts.GetByPatientIdAsync(identity.PatientId, cancellationToken) is { } owner
                ? await InternalUserAssembler.FromAccountAsync(owner, identities, establishments, timeProvider.GetUtcNow(), cancellationToken)
                : InternalUserAssembler.FromIdentity(identity);
        }

        throw new NotFoundException("No se encontró el usuario.");
    }
}
