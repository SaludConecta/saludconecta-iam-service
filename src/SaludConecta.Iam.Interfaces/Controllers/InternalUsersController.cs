using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Internal;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Internal;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Service-to-service queries and re-authentication. Requires a SERVICE token; never exposed by the gateway.</summary>
[ApiController]
[Route("internal/v1")]
[Authorize(Policy = AuthorizationPolicies.Service)]
[Tags("IAM")]
public sealed class InternalUsersController(
    IQueryHandler<GetInternalUserQuery, InternalUserView> getUser,
    IQueryHandler<ResolvePatientByDocumentQuery, InternalUserView> resolvePatient,
    ICommandHandler<VerifyCredentialsCommand, bool> verifyCredentials) : ControllerBase
{
    /// <summary>US027: user data for C&amp;T, CCC and CI.</summary>
    [HttpGet("users/{userId:guid}")]
    [ProducesResponseType<InternalUserResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<InternalUserResource>> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var result = await getUser.HandleAsync(new GetInternalUserQuery(userId), cancellationToken);
        return Ok(InternalUserResourceAssembler.ToResource(result));
    }

    /// <summary>US015: resolves a patient by document (patient search in CCC).</summary>
    [HttpGet("patient-accounts")]
    [ProducesResponseType<InternalUserResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<InternalUserResource>> ResolvePatientAsync(
        [FromQuery] string? documentType,
        [FromQuery] string? documentNumber,
        CancellationToken cancellationToken)
    {
        var result = await resolvePatient.HandleAsync(new ResolvePatientByDocumentQuery(documentType, documentNumber), cancellationToken);
        return Ok(InternalUserResourceAssembler.ToResource(result));
    }

    /// <summary>US035: re-authentication before an emergency access (counts as a failed attempt if invalid).</summary>
    [HttpPost("credentials/verify")]
    [ProducesResponseType<VerifyCredentialsResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked, "application/problem+json")]
    public async Task<ActionResult<VerifyCredentialsResource>> VerifyCredentialsAsync(
        VerifyCredentialsRequestResource request,
        CancellationToken cancellationToken)
    {
        var valid = await verifyCredentials.HandleAsync(new VerifyCredentialsCommand(request.AccountId!.Value, request.Password), cancellationToken);
        return Ok(new VerifyCredentialsResource(valid));
    }
}
