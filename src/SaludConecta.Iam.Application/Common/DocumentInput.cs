using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Common;

internal static class DocumentInput
{
    public const string TypeField = "documentType";

    /// <summary>Parses type + number, recording errors under documentType / documentNumber.</summary>
    public static DocumentNumber? Parse(string? documentType, string? documentNumber, ValidationCollector errors)
    {
        if (!DocumentNumber.TryParseType(documentType, out var type))
        {
            errors.Add(TypeField, "Seleccione un tipo de documento válido (DNI, CE o PASSPORT)");
            return null;
        }

        return errors.Capture(() => DocumentNumber.Create(type, documentNumber));
    }
}
