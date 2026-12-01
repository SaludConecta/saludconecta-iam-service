using SaludConecta.Iam.Application.Profile;
using SaludConecta.Iam.Interfaces.Resources.Accounts;
using SaludConecta.Iam.Interfaces.Resources.Profile;

namespace SaludConecta.Iam.Interfaces.Assemblers;

public static class ProfileResourceAssembler
{
    public static ProfileResource ToResource(ProfileView view) => new(
        view.AccountId,
        view.Role,
        view.FirstNames,
        view.LastNames,
        view.Email,
        view.Phone,
        view.DocumentType,
        view.DocumentNumber,
        view.PatientId,
        view.Establishment is { } establishment ? new EstablishmentSummaryResource(establishment.EstablishmentId, establishment.Name) : null,
        view.Profession);
}
