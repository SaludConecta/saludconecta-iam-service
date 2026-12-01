using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Domain.Model;

/// <summary>
/// Known patient of the network, with or without an app account.
/// A PATIENT account always points to one of these through <see cref="PatientId"/>.
/// </summary>
public sealed class PatientIdentity
{
    private DocumentType _documentType;
    private string _documentNumber = string.Empty;

    private PatientIdentity()
    {
        // Required by EF Core.
    }

    public Guid PatientId { get; private set; }

    public DocumentNumber Document => DocumentNumber.Rehydrate(_documentType, _documentNumber);

    public string FirstNames { get; private set; } = string.Empty;

    public string LastNames { get; private set; } = string.Empty;

    public string FullName => $"{FirstNames} {LastNames}";

    public DateOnly? BirthDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static PatientIdentity Create(
        Guid patientId,
        DocumentNumber document,
        string? firstNames,
        string? lastNames,
        DateOnly? birthDate,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (patientId == Guid.Empty)
        {
            throw new ArgumentException("A patient identifier is required.", nameof(patientId));
        }

        return new PatientIdentity
        {
            PatientId = patientId,
            _documentType = document.Type,
            _documentNumber = document.Number,
            FirstNames = Guard.RequiredText(firstNames, "firstNames", "Ingrese los nombres"),
            LastNames = Guard.RequiredText(lastNames, "lastNames", "Ingrese los apellidos"),
            BirthDate = birthDate,
            CreatedAt = now,
        };
    }
}
