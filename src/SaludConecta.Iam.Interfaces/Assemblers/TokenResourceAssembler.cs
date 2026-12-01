using SaludConecta.Iam.Application.ServiceTokens;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Interfaces.Resources.Sessions;

namespace SaludConecta.Iam.Interfaces.Assemblers;

public static class TokenResourceAssembler
{
    public static TokenResource ToResource(TokenResult result) =>
        new(result.AccessToken, result.ExpiresIn, result.RefreshToken, result.Role);

    public static ServiceTokenResource ToResource(ServiceTokenResult result) =>
        new(result.AccessToken, result.ExpiresIn, result.Role);
}
