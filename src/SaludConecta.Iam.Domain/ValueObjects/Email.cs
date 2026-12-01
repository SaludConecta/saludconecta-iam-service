using System.Text.RegularExpressions;
using SaludConecta.Iam.Domain.Common;

namespace SaludConecta.Iam.Domain.ValueObjects;

/// <summary>E-mail address, normalized to lower case.</summary>
public sealed partial record Email
{
    public const string Field = "email";
    private const int MaxLength = 254;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string? value)
    {
        var normalized = (value ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized.Length is 0 or > MaxLength || !EmailPattern().IsMatch(normalized))
        {
            throw new DomainValidationException(Field, "Ingrese un correo electrónico válido");
        }

        return new Email(normalized);
    }

    public static Email Rehydrate(string value) => new(value);

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
