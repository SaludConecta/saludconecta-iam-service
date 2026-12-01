using System.Security.Claims;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.Infrastructure.Security;

namespace SaludConecta.Iam.Interfaces.Security;

public static class ClaimsPrincipalExtensions
{
    public static AccountId GetAccountId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(IamClaimTypes.Subject), out var value)
            ? new AccountId(value)
            : throw new AuthenticationFailedException("El token no identifica una cuenta.");

    public static SessionId GetSessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(IamClaimTypes.SessionId), out var value)
            ? new SessionId(value)
            : throw new AuthenticationFailedException("El token no identifica una sesión.");
}
