namespace SaludConecta.Iam.Interfaces.Security;

public static class AuthorizationPolicies
{
    /// <summary>Any end user (PATIENT, PROFESSIONAL or ADMIN); service tokens are excluded.</summary>
    public const string AuthenticatedUser = nameof(AuthenticatedUser);

    public const string Admin = nameof(Admin);

    public const string AdminOrProfessional = nameof(AdminOrProfessional);

    /// <summary>Client-credentials token (role SERVICE) for /internal/v1.</summary>
    public const string Service = nameof(Service);
}
