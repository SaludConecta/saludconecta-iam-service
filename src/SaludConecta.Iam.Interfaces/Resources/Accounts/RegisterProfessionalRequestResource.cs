using System.ComponentModel.DataAnnotations;

namespace SaludConecta.Iam.Interfaces.Resources.Accounts;

/// <summary>RegisterProfessionalRequest (contract).</summary>
public sealed record RegisterProfessionalRequestResource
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

    [Required(ErrorMessage = "Seleccione la profesión")]
    public string? Profession { get; init; }

    [Required(ErrorMessage = "Seleccione el establecimiento")]
    public Guid? EstablishmentId { get; init; }

    [Required(ErrorMessage = "Ingrese la contraseña temporal")]
    public string? TemporaryPassword { get; init; }
}
