using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

public sealed record GetProfessionalAccountQuery(AccountId AccountId);

/// <summary>US005: professional detail (ADMIN).</summary>
public sealed class GetProfessionalAccountQueryHandler(
    IUserAccountRepository accounts,
    IEstablishmentRepository establishments,
    TimeProvider timeProvider) : IQueryHandler<GetProfessionalAccountQuery, ProfessionalAccountView>
{
    public async Task<ProfessionalAccountView> HandleAsync(GetProfessionalAccountQuery query, CancellationToken cancellationToken)
    {
        var account = await ProfessionalLookup.GetRequiredAsync(accounts, query.AccountId, cancellationToken);
        return await ProfessionalLookup.ToViewAsync(account, establishments, timeProvider.GetUtcNow(), cancellationToken);
    }
}

internal static class ProfessionalLookup
{
    public const string NotFound = "No se encontró el profesional.";

    public static async Task<UserAccount> GetRequiredAsync(
        IUserAccountRepository accounts,
        AccountId accountId,
        CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        return account is { Role: UserRole.PROFESSIONAL } ? account : throw new NotFoundException(NotFound);
    }

    public static async Task<ProfessionalAccountView> ToViewAsync(
        UserAccount account,
        IEstablishmentRepository establishments,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var establishment = await establishments.GetByIdAsync(account.EstablishmentId!.Value, cancellationToken);
        var catalog = establishment is null
            ? new Dictionary<EstablishmentId, Establishment>()
            : new Dictionary<EstablishmentId, Establishment> { [establishment.Id] = establishment };
        return ProfessionalAccountMapper.ToView(account, catalog, now);
    }
}
