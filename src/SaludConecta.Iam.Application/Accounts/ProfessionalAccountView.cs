using SaludConecta.Iam.Application.Establishments;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

/// <summary>ProfessionalAccount (contract).</summary>
public sealed record ProfessionalAccountView(
    Guid AccountId,
    string FullName,
    string DocumentNumber,
    string Email,
    string Profession,
    EstablishmentSummaryView Establishment,
    string Status,
    DateTimeOffset CreatedAt);

public sealed record PageView<T>(IReadOnlyList<T> Items, int Page, int Size, int Total);

internal static class ProfessionalAccountMapper
{
    public static ProfessionalAccountView ToView(
        UserAccount account,
        IReadOnlyDictionary<EstablishmentId, Establishment> establishments,
        DateTimeOffset now)
    {
        var establishmentId = account.EstablishmentId!.Value;
        var name = establishments.TryGetValue(establishmentId, out var establishment) ? establishment.Name : string.Empty;
        return new ProfessionalAccountView(
            account.Id.Value,
            account.FullName,
            account.Document.Number,
            account.Email.Value,
            account.Profession?.ToString() ?? string.Empty,
            new EstablishmentSummaryView(establishmentId.Value, name),
            account.StatusAt(now).ToString(),
            account.CreatedAt);
    }
}
