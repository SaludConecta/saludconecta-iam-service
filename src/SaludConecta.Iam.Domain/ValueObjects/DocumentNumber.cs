using System.Text.RegularExpressions;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;

namespace SaludConecta.Iam.Domain.ValueObjects;

/// <summary>Identity document: type + number (DNI: 8 digits; CE and passport: up to 12 alphanumeric characters).</summary>
public sealed partial record DocumentNumber
{
    public const string Field = "documentNumber";

    private DocumentNumber(DocumentType type, string number)
    {
        Type = type;
        Number = number;
    }

    public DocumentType Type { get; }

    public string Number { get; }

    public static DocumentNumber Create(DocumentType type, string? number)
    {
        var normalized = (number ?? string.Empty).Trim().ToUpperInvariant();
        switch (type)
        {
            case DocumentType.DNI when !DniPattern().IsMatch(normalized):
                throw new DomainValidationException(Field, "Ingrese los 8 dígitos de su DNI");
            case DocumentType.CE when !AlphanumericPattern().IsMatch(normalized):
                throw new DomainValidationException(Field, "El carné de extranjería debe tener hasta 12 caracteres alfanuméricos");
            case DocumentType.PASSPORT when !AlphanumericPattern().IsMatch(normalized):
                throw new DomainValidationException(Field, "El pasaporte debe tener hasta 12 caracteres alfanuméricos");
            default:
                return new DocumentNumber(type, normalized);
        }
    }

    /// <summary>Rebuilds an already validated document (persistence).</summary>
    public static DocumentNumber Rehydrate(DocumentType type, string number) => new(type, number);

    public static bool TryParseType(string? value, out DocumentType type) =>
        EnumName.TryParse(value, out type);

    public override string ToString() => $"{Type}:{Number}";

    [GeneratedRegex("^[0-9]{8}$")]
    private static partial Regex DniPattern();

    [GeneratedRegex("^[A-Z0-9]{1,12}$")]
    private static partial Regex AlphanumericPattern();
}
