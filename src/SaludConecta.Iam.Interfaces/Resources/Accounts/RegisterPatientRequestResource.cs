using System.ComponentModel.DataAnnotations;

namespace SaludConecta.Iam.Interfaces.Resources.Accounts;

/// <summary>RegisterPatientRequest (contract).</summary>
public sealed record RegisterPatientRequestResource
{
    [Required(ErrorMessage = "Seleccione el tipo de documento")]
    public string? DocumentType { get; init; }

    [Required(ErrorMessage = "Ingrese el número de documento")]
    public string? DocumentNumber { get; init; }

    [Required(ErrorMessage = "Ingrese los nombres")]
    public string? FirstNames { get; init; }

    [Required(ErrorMessage = "Ingrese los apellidos")]
    public string? LastNames { get; init; }

    [Required(ErrorMessage = "Ingrese el correo electrónico")]
    public string? Email { get; init; }

    public string? Phone { get; init; }

    [Required(ErrorMessage = "Ingrese una contraseña")]
    public string? Password { get; init; }
}
