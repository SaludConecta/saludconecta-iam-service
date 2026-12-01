using System.ComponentModel.DataAnnotations;

namespace SaludConecta.Iam.Interfaces.Resources.Accounts;

/// <summary>DeactivationRequest (contract).</summary>
public sealed record DeactivationRequestResource
{
    [Required(ErrorMessage = "Indique el motivo de la desactivación")]
    public string? Reason { get; init; }
}
