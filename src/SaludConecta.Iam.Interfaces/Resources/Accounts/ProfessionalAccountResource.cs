namespace SaludConecta.Iam.Interfaces.Resources.Accounts;

/// <summary>EstablishmentSummary (contract).</summary>
public sealed record EstablishmentSummaryResource(Guid EstablishmentId, string Name);

/// <summary>ProfessionalAccount (contract).</summary>
public sealed record ProfessionalAccountResource(
    Guid AccountId,
    string FullName,
    string DocumentNumber,
    string Email,
    string Profession,
    EstablishmentSummaryResource Establishment,
    string Status,
    DateTimeOffset CreatedAt);

/// <summary>ProfessionalAccountPage (contract).</summary>
public sealed record ProfessionalAccountPageResource(IReadOnlyList<ProfessionalAccountResource> Items, int Page, int Size, int Total);
