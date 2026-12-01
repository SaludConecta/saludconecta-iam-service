using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.ServiceTokens;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Sessions;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Client credentials for internal calls (TS002). Never exposed by the gateway.</summary>
[ApiController]
[AllowAnonymous]
[Route("internal/v1/service-tokens")]
[Tags("IAM")]
public sealed class ServiceTokensController(ICommandHandler<IssueServiceTokenCommand, TokenResult> handler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TokenResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<TokenResource>> IssueAsync(ServiceTokenRequestResource request, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new IssueServiceTokenCommand(request.ClientId!, request.ClientSecret!), cancellationToken);
        return Ok(TokenResourceAssembler.ToResource(result));
    }
}
