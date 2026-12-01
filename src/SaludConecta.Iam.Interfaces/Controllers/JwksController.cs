using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludConecta.Iam.Infrastructure.Security;
using SaludConecta.Iam.Interfaces.Resources;

namespace SaludConecta.Iam.Interfaces.Controllers;

/// <summary>Public keys used by the gateway and the other services to validate IAM JWTs (TS002).</summary>
[ApiController]
[AllowAnonymous]
[Route(".well-known/jwks.json")]
[Tags("IAM")]
public sealed class JwksController(RsaSigningKeyProvider keyProvider) : ControllerBase
{
    [HttpGet]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    [ProducesResponseType<JwksResource>(StatusCodes.Status200OK)]
    public ActionResult<JwksResource> GetJwks() => Ok(new JwksResource([keyProvider.GetPublicJwk()]));
}
