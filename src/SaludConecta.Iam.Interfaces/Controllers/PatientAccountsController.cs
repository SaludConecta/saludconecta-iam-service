using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Accounts;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Patient self-registration (US001, RF-01).</summary>
[ApiController]
[Route("api/v1/patient-accounts")]
[Tags("IAM")]
public sealed class PatientAccountsController(
    ICommandHandler<RegisterPatientCommand, AccountCreatedResult> registerPatient) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType<AccountCreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AccountCreatedResource>> RegisterAsync(
        RegisterPatientRequestResource request,
        CancellationToken cancellationToken)
    {
        var result = await registerPatient.HandleAsync(AccountResourceAssembler.ToCommand(request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, AccountResourceAssembler.ToResource(result));
    }
}
