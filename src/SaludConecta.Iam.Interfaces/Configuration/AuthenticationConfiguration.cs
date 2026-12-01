using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Infrastructure.Security;
using SaludConecta.Iam.Interfaces.Security;

namespace SaludConecta.Iam.Interfaces.Configuration;

public static class AuthenticationConfiguration
{
    /// <summary>
    /// Validates the JWTs issued by this same service (defense in depth: the gateway validates them too).
    /// </summary>
    public static IServiceCollection AddIamAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<RsaSigningKeyProvider, IOptions<JwtOptions>>((options, keyProvider, jwtOptions) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwtOptions.Value.Issuer,
                    ValidAudience = jwtOptions.Value.Audience,
                    IssuerSigningKey = keyProvider.ValidationKey,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    NameClaimType = IamClaimTypes.Subject,
                    RoleClaimType = IamClaimTypes.Role,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = RejectRevokedSessionsAsync };
            });

        var authenticatedUser = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(nameof(UserRole.PATIENT), nameof(UserRole.PROFESSIONAL), nameof(UserRole.ADMIN))
            .Build();

        // Endpoints without explicit metadata require an end-user token (secure by default).
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(authenticatedUser)
            .AddPolicy(AuthorizationPolicies.AuthenticatedUser, authenticatedUser)
            .AddPolicy(AuthorizationPolicies.Admin, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(nameof(UserRole.ADMIN)))
            .AddPolicy(AuthorizationPolicies.AdminOrProfessional, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(nameof(UserRole.ADMIN), nameof(UserRole.PROFESSIONAL)))
            .AddPolicy(AuthorizationPolicies.Service, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(ServiceRoles.Service));

        return services;
    }

    /// <summary>A signed-out or revoked session invalidates its access tokens immediately in this service.</summary>
    private static async Task RejectRevokedSessionsAsync(TokenValidatedContext context)
    {
        var sessionClaim = context.Principal?.FindFirst(IamClaimTypes.SessionId)?.Value;
        if (sessionClaim is null)
        {
            return; // Service tokens carry no session.
        }

        var isActive = Guid.TryParse(sessionClaim, out var sessionId)
                       && await context.HttpContext.RequestServices
                           .GetRequiredService<IQueryHandler<SessionStatusQuery, bool>>()
                           .HandleAsync(new SessionStatusQuery(new SessionId(sessionId)), context.HttpContext.RequestAborted);
        if (!isActive)
        {
            context.Fail("The session is no longer active.");
        }
    }
}
