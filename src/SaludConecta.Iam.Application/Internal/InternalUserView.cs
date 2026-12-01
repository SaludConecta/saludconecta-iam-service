using SaludConecta.Iam.Application.Establishments;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.Application.Internal;

/// <summary>InternalUser (contract). Document and birth date are only filled for patients.</summary>
public sealed record InternalUserView(
    Guid UserId,
    string Role,
    string FullName,
    EstablishmentSummaryView? Establishment,
    Guid? PatientId,
    string? DocumentType,
    string? DocumentNumber,
    DateOnly? BirthDate,
    string? Status,
    bool HasAccount);

internal static class InternalUserAssembler
{
    public static async Task<InternalUserView> FromAccountAsync(
        UserAccount account,
        IPatientIdentityRepository identities,
        IEstablishmentRepository establishments,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        EstablishmentSummaryView? establishment = null;
        if (account.EstablishmentId is { } establishmentId
            && await establishments.GetByIdAsync(establishmentId, cancellationToken) is { } found)
        {
            establishment = new EstablishmentSummaryView(found.Id.Value, found.Name);
        }

        var isPatient = account.Role == UserRole.PATIENT;
        var identity = isPatient && account.PatientId is { } patientId
            ? await identities.GetByIdAsync(patientId, cancellationToken)
            : null;

        return new InternalUserView(
            account.Id.Value,
            account.Role.ToString(),
            account.FullName,
            establishment,
            account.PatientId,
            isPatient ? account.Document.Type.ToString() : null,
            isPatient ? account.Document.Number : null,
            identity?.BirthDate,
            account.StatusAt(now).ToString(),
            HasAccount: true);
    }

    /// <summary>Known patient without app account: the userId is its patientId.</summary>
    public static InternalUserView FromIdentity(PatientIdentity identity) => new(
        identity.PatientId,
        nameof(UserRole.PATIENT),
        identity.FullName,
        null,
        identity.PatientId,
        identity.Document.Type.ToString(),
        identity.Document.Number,
        identity.BirthDate,
        null,
        HasAccount: false);
}
