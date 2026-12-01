using SaludConecta.Iam.Infrastructure.Security;

namespace SaludConecta.Iam.Interfaces.Resources;

/// <summary>Jwks (contract).</summary>
public sealed record JwksResource(IReadOnlyList<PublicJsonWebKey> Keys);
