using SaludConecta.Iam.Interfaces.Resources.Accounts;

namespace SaludConecta.Iam.Interfaces.Resources.Profile;

/// <summary>Profile (contract).</summary>
public sealed record ProfileResource(
    Guid AccountId,
    string Role,
    string FirstNames,
    string LastNames,
    string Email,
    string? Phone,
    string DocumentType,
    string DocumentNumber,
    Guid? PatientId,
    EstablishmentSummaryResource? Establishment,
    string? Profession);
