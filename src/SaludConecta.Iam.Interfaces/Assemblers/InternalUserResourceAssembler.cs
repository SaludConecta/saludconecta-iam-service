using SaludConecta.Iam.Application.Internal;
using SaludConecta.Iam.Interfaces.Resources.Accounts;
using SaludConecta.Iam.Interfaces.Resources.Internal;

namespace SaludConecta.Iam.Interfaces.Assemblers;

public static class InternalUserResourceAssembler
{
    public static InternalUserResource ToResource(InternalUserView view) => new(
        view.UserId,
        view.Role,
        view.FullName,
        view.Establishment is { } establishment ? new EstablishmentSummaryResource(establishment.EstablishmentId, establishment.Name) : null,
        view.PatientId,
        view.DocumentType,
        view.DocumentNumber,
        view.BirthDate,
        view.Status,
        view.HasAccount);
}
