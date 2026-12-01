using System.ComponentModel.DataAnnotations;

namespace SaludConecta.Iam.Interfaces.Resources.Sessions;

/// <summary>SignInRequest (contract).</summary>
public sealed record SignInRequestResource
{
    [Required(ErrorMessage = "Ingrese su correo electrónico")]
    public string? Email { get; init; }

    [Required(ErrorMessage = "Ingrese su contraseña")]
    public string? Password { get; init; }
}

/// <summary>RefreshRequest (contract).</summary>
public sealed record RefreshRequestResource
{
    [Required(ErrorMessage = "Ingrese el token de renovación")]
    public string? RefreshToken { get; init; }
}
