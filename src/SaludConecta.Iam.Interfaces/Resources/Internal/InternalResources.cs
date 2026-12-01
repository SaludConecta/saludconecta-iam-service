using System.ComponentModel.DataAnnotations;
using SaludConecta.Iam.Interfaces.Resources.Accounts;

namespace SaludConecta.Iam.Interfaces.Resources.Internal;

/// <summary>InternalUser (contract).</summary>
public sealed record InternalUserResource(
    Guid UserId,
    string Role,
    string FullName,
    EstablishmentSummaryResource? Establishment,
    Guid? PatientId,
    string? DocumentType,
    string? DocumentNumber,
    DateOnly? BirthDate,
    string? Status,
    bool HasAccount);

/// <summary>VerifyCredentialsRequest (contract).</summary>
public sealed record VerifyCredentialsRequestResource
{
    [Required(ErrorMessage = "Ingrese el accountId")]
    public Guid? AccountId { get; init; }

    [Required(ErrorMessage = "Ingrese la contraseña")]
    public string? Password { get; init; }
}

/// <summary>VerifyCredentialsResponse (contract).</summary>
public sealed record VerifyCredentialsResource(bool Valid);
