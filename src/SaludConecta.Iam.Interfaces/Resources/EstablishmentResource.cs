namespace SaludConecta.Iam.Interfaces.Resources;

/// <summary>Establishment (contract).</summary>
public sealed record EstablishmentResource(Guid EstablishmentId, string Name, string Level, string? District);
