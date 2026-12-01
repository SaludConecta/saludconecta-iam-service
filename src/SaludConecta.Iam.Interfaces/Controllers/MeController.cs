using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Profile;
using SaludConecta.Iam.Interfaces.Assemblers;
using SaludConecta.Iam.Interfaces.Resources.Profile;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Own profile and contact data (US006, RF-04).</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)]
[Tags("IAM")]
public sealed class MeController(
    IQueryHandler<GetProfileQuery, ProfileView> getProfile,
    ICommandHandler<UpdateContactCommand, ProfileView> updateContact) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProfileResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<ProfileResource>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await getProfile.HandleAsync(new GetProfileQuery(User.GetAccountId()), cancellationToken);
        return Ok(ProfileResourceAssembler.ToResource(result));
    }

    [HttpPatch("contact")]
    [ProducesResponseType<ProfileResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ProfileResource>> UpdateContactAsync(UpdateContactRequestResource request, CancellationToken cancellationToken)
    {
        var result = await updateContact.HandleAsync(
            new UpdateContactCommand(User.GetAccountId(), request.Email, request.PhoneSpecified, request.Phone),
            cancellationToken);
        return Ok(ProfileResourceAssembler.ToResource(result));
    }
}
