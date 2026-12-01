namespace SaludConecta.Iam.Application.Common;

internal static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static void Validate(string? password, string field, ValidationCollector errors)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
        {
            errors.Add(field, $"La contraseña debe tener al menos {MinLength} caracteres");
        }
        else if (password.Length > MaxLength)
        {
            errors.Add(field, $"La contraseña debe tener como máximo {MaxLength} caracteres");
        }
    }
}
