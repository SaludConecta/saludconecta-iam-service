using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Establishments;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Establishments of the network (US004).</summary>
[ApiController]
[Route("api/v1/establishments")]
[Authorize(Policy = AuthorizationPolicies.AdminOrProfessional)]
[Tags("IAM")]
public sealed class EstablishmentsController(
    IQueryHandler<ListEstablishmentsQuery, IReadOnlyList<EstablishmentView>> listEstablishments) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<EstablishmentResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<EstablishmentResource>>> ListAsync(CancellationToken cancellationToken)
    {
        var result = await listEstablishments.HandleAsync(new ListEstablishmentsQuery(), cancellationToken);
        return Ok(result.Select(ProfessionalAccountResourceAssembler.ToResource).ToList());
    }
}
