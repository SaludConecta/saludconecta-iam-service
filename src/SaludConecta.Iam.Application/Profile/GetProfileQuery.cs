using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Profile;

public sealed record GetProfileQuery(AccountId AccountId);

/// <summary>US006: profile of the signed-in user.</summary>
public sealed class GetProfileQueryHandler(IUserAccountRepository accounts, IEstablishmentRepository establishments)
    : IQueryHandler<GetProfileQuery, ProfileView>
{
    public async Task<ProfileView> HandleAsync(GetProfileQuery query, CancellationToken cancellationToken)
    {
        var account = await ProfileAssembler.GetOwnAccountAsync(accounts, query.AccountId, cancellationToken);
        return await ProfileAssembler.ToViewAsync(account, establishments, cancellationToken);
    }
}
