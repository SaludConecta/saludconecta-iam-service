using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Accounts;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Accounts;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Staff management by administrators (US004, US005, RF-03).</summary>
[ApiController]
[Route("api/v1/professional-accounts")]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Tags("IAM")]
public sealed class ProfessionalAccountsController(
    ICommandHandler<RegisterProfessionalCommand, AccountCreatedResult> registerProfessional,
    IQueryHandler<ListProfessionalAccountsQuery, PageView<ProfessionalAccountView>> listProfessionals) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AccountCreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<AccountCreatedResource>> RegisterAsync(
        RegisterProfessionalRequestResource request,
        CancellationToken cancellationToken)
    {
        var result = await registerProfessional.HandleAsync(ProfessionalAccountResourceAssembler.ToCommand(request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, AccountResourceAssembler.ToResource(result));
    }

    [HttpGet]
    [ProducesResponseType<ProfessionalAccountPageResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    public async Task<ActionResult<ProfessionalAccountPageResource>> ListAsync(
        [FromQuery] string? document,
        [FromQuery] Guid? establishmentId,
        [FromQuery] string? profession,
        [FromQuery] string? status,
        [FromQuery] int? page,
        [FromQuery] int? size,
        CancellationToken cancellationToken)
    {
        var result = await listProfessionals.HandleAsync(
            new ListProfessionalAccountsQuery(document, establishmentId, profession, status, page, size),
            cancellationToken);
        return Ok(ProfessionalAccountResourceAssembler.ToResource(result));
    }
}
