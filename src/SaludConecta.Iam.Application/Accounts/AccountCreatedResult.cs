namespace SaludConecta.Iam.Application.Accounts;

public sealed record AccountCreatedResult(Guid AccountId, Guid? PatientId);

internal static class AccountMessages
{
    public const string DocumentAlreadyRegistered = "El documento ya está registrado.";
    public const string EmailAlreadyRegistered = "El correo ya está registrado.";
}
