namespace SaludConecta.Iam.Interfaces.Resources.Accounts;

/// <summary>AccountCreated (contract).</summary>
public sealed record AccountCreatedResource(Guid AccountId, Guid? PatientId);
