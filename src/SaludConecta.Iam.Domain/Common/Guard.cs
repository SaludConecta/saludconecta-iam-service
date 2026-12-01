namespace SaludConecta.Iam.Domain.Common;

internal static class Guard
{
    public static string RequiredText(string? value, string field, string message, int maxLength = 100)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainValidationException(field, message);
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainValidationException(field, $"Ingrese como máximo {maxLength} caracteres.");
        }

        return trimmed;
    }
}
