using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Application.Establishments;
using SaludConecta.Iam.Interfaces.Resources;
using SaludConecta.Iam.Interfaces.Resources.Accounts;

namespace SaludConecta.Iam.Interfaces.Assemblers;

public static class ProfessionalAccountResourceAssembler
{
    public static RegisterProfessionalCommand ToCommand(RegisterProfessionalRequestResource resource) => new(
        resource.DocumentType,
        resource.DocumentNumber,
        resource.FirstNames,
        resource.LastNames,
        resource.Email,
        resource.Profession,
        resource.EstablishmentId,
        resource.TemporaryPassword);

    public static ProfessionalAccountResource ToResource(ProfessionalAccountView view) => new(
        view.AccountId,
        view.FullName,
        view.DocumentNumber,
        view.Email,
        view.Profession,
        new EstablishmentSummaryResource(view.Establishment.EstablishmentId, view.Establishment.Name),
        view.Status,
        view.CreatedAt);

    public static ProfessionalAccountPageResource ToResource(PageView<ProfessionalAccountView> page) =>
        new(page.Items.Select(ToResource).ToList(), page.Page, page.Size, page.Total);

    public static EstablishmentResource ToResource(EstablishmentView view) =>
        new(view.EstablishmentId, view.Name, view.Level, view.District);
}
