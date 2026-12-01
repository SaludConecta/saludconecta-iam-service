namespace SaludConecta.Iam.Infrastructure.Seed;

/// <summary>Shape of saludconecta-contracts/seed/users.json (fictitious data only).</summary>
internal sealed record SeedDocument(
    IReadOnlyList<SeedEstablishment>? Establishments,
    IReadOnlyList<SeedAccount>? Accounts,
    IReadOnlyList<SeedPatient>? PatientsWithoutAccount,
    IReadOnlyList<SeedServiceClient>? ServiceClients);

internal sealed record SeedEstablishment(Guid EstablishmentId, string Name, string Level, string? District);

internal sealed record SeedAccount(
    string Role,
    string Email,
    string Password,
    string DocumentType,
    string DocumentNumber,
    string FirstNames,
    string LastNames,
    string? Profession,
    Guid? EstablishmentId,
    DateOnly? BirthDate,
    Guid? PatientId);

internal sealed record SeedPatient(
    string DocumentType,
    string DocumentNumber,
    string FirstNames,
    string LastNames,
    DateOnly? BirthDate,
    Guid PatientId);

internal sealed record SeedServiceClient(string ClientId, string ClientSecret);
