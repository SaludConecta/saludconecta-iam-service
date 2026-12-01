using System.ComponentModel.DataAnnotations;

namespace SaludConecta.Iam.Interfaces.Resources.Sessions;

/// <summary>ServiceTokenRequest (contract).</summary>
public sealed record ServiceTokenRequestResource
{
    [Required(ErrorMessage = "Ingrese el clientId")]
    public string? ClientId { get; init; }

    [Required(ErrorMessage = "Ingrese el clientSecret")]
    public string? ClientSecret { get; init; }
}
