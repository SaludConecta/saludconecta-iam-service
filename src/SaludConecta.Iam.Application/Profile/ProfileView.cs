using SaludConecta.Iam.Application.Establishments;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Profile;

/// <summary>Profile (contract).</summary>
public sealed record ProfileView(
    Guid AccountId,
    string Role,
    string FirstNames,
    string LastNames,
    string Email,
    string? Phone,
    string DocumentType,
    string DocumentNumber,
    Guid? PatientId,
    EstablishmentSummaryView? Establishment,
    string? Profession);

internal static class ProfileAssembler
{
    public static async Task<UserAccount> GetOwnAccountAsync(
        IUserAccountRepository accounts,
        AccountId accountId,
        CancellationToken cancellationToken) =>
        await accounts.GetByIdAsync(accountId, cancellationToken) is { IsInactive: false } account
            ? account
            : throw new AuthenticationFailedException("La cuenta no está disponible.");

    public static async Task<ProfileView> ToViewAsync(
        UserAccount account,
        IEstablishmentRepository establishments,
        CancellationToken cancellationToken)
    {
        EstablishmentSummaryView? establishment = null;
        if (account.EstablishmentId is { } establishmentId
            && await establishments.GetByIdAsync(establishmentId, cancellationToken) is { } found)
        {
            establishment = new EstablishmentSummaryView(found.Id.Value, found.Name);
        }

        return new ProfileView(
            account.Id.Value,
            account.Role.ToString(),
            account.FirstNames,
            account.LastNames,
            account.Email.Value,
            account.Phone,
            account.Document.Type.ToString(),
            account.Document.Number,
            account.PatientId,
            establishment,
            account.Profession?.ToString());
    }
}
