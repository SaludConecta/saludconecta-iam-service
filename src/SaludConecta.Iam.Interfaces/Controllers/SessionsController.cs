using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Sessions;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Sign-in, refresh and sign-out (US002, RF-02).</summary>
[ApiController]
[Route("api/v1/sessions")]
[Tags("IAM")]
public sealed class SessionsController(
    ICommandHandler<SignInCommand, TokenResult> signIn,
    ICommandHandler<RefreshSessionCommand, TokenResult> refresh,
    ICommandHandler<SignOutCommand, Unit> signOut) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType<TokenResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked, "application/problem+json")]
    public async Task<ActionResult<TokenResource>> SignInAsync(SignInRequestResource request, CancellationToken cancellationToken)
    {
        var result = await signIn.HandleAsync(new SignInCommand(request.Email, request.Password), cancellationToken);
        return Ok(TokenResourceAssembler.ToResource(result));
    }

    /// <summary>Public with a refresh token: the access token may already be expired.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<TokenResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<TokenResource>> RefreshAsync(RefreshRequestResource request, CancellationToken cancellationToken)
    {
        var result = await refresh.HandleAsync(new RefreshSessionCommand(request.RefreshToken), cancellationToken);
        return Ok(TokenResourceAssembler.ToResource(result));
    }

    [HttpDelete("current")]
    [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<IActionResult> SignOutAsync(CancellationToken cancellationToken)
    {
        await signOut.HandleAsync(new SignOutCommand(User.GetAccountId(), User.GetSessionId()), cancellationToken);
        return NoContent();
    }
}
