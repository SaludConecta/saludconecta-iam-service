using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Interfaces.Resources.Accounts;

namespace SaludConecta.Iam.Interfaces.Assemblers;

public static class AccountResourceAssembler
{
    public static RegisterPatientCommand ToCommand(RegisterPatientRequestResource resource) => new(
        resource.DocumentType,
        resource.DocumentNumber,
        resource.FirstNames,
        resource.LastNames,
        resource.Email,
        resource.Phone,
        resource.Password);

    public static AccountCreatedResource ToResource(AccountCreatedResult result) => new(result.AccountId, result.PatientId);
}
