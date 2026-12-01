using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.Infrastructure.Persistence;

namespace SaludConecta.Iam.Infrastructure.Seed;

/// <summary>
/// Idempotent load of seed/users.json: establishments, demo accounts (with fixed patientId),
/// patients without account and service clients. Existing rows are never duplicated.
/// </summary>
internal sealed class DatabaseSeeder(
    IamDbContext dbContext,
    ISecretHasher secretHasher,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options,
    IHostEnvironment environment,
    ILogger<DatabaseSeeder> logger)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var seedOptions = options.Value;
        if (!seedOptions.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(seedOptions.Path))
        {
            throw new InvalidOperationException("Seed:Path is required when Seed:Enabled is true.");
        }

        var path = Path.IsPathRooted(seedOptions.Path)
            ? seedOptions.Path
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, seedOptions.Path));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Seed file not found.", path);
        }

        await using var stream = File.OpenRead(path);
        var document = await JsonSerializer.DeserializeAsync<SeedDocument>(stream, SerializerOptions, cancellationToken)
                       ?? throw new InvalidOperationException("Seed file is empty.");
        var now = timeProvider.GetUtcNow();

        var establishments = await SeedEstablishmentsAsync(document, cancellationToken);
        var identities = await SeedPatientIdentitiesAsync(document, now, cancellationToken);
        var accounts = await SeedAccountsAsync(document, now, cancellationToken);
        var clients = await SeedServiceClientsAsync(document, now, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation(
            "Seed applied: {Establishments} establishments, {Identities} patient identities, {Accounts} accounts, {Clients} service clients added",
            establishments,
            identities,
            accounts,
            clients);
    }

    private async Task<int> SeedEstablishmentsAsync(SeedDocument document, CancellationToken cancellationToken)
    {
        var added = 0;
        foreach (var item in document.Establishments ?? [])
        {
            var id = new EstablishmentId(item.EstablishmentId);
            var existing = await dbContext.Establishments.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing is null)
            {
                dbContext.Establishments.Add(Establishment.Create(id, item.Name, item.Level, item.District));
                added++;
            }
            else
            {
                existing.Update(item.Name, item.Level, item.District);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return added;
    }

    private async Task<int> SeedPatientIdentitiesAsync(SeedDocument document, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var patients = (document.PatientsWithoutAccount ?? [])
            .Select(p => (p.PatientId, p.DocumentType, p.DocumentNumber, p.FirstNames, p.LastNames, p.BirthDate))
            .Concat((document.Accounts ?? [])
                .Where(a => a.Role == nameof(UserRole.PATIENT) && a.PatientId is not null)
                .Select(a => (a.PatientId!.Value, a.DocumentType, a.DocumentNumber, a.FirstNames, a.LastNames, a.BirthDate)));

        var added = 0;
        foreach (var (patientId, documentType, documentNumber, firstNames, lastNames, birthDate) in patients)
        {
            if (await dbContext.PatientIdentities.AnyAsync(i => i.PatientId == patientId, cancellationToken))
            {
                continue;
            }

            var documentValue = ParseDocument(documentType, documentNumber);
            var byDocument = await dbContext.PatientIdentities.AnyAsync(
                i => EF.Property<DocumentType>(i, "_documentType") == documentValue.Type
                     && EF.Property<string>(i, "_documentNumber") == documentValue.Number,
                cancellationToken);
            if (byDocument)
            {
                logger.LogWarning("Seed patient {PatientId} skipped: its document is already registered with another patientId", patientId);
                continue;
            }

            dbContext.PatientIdentities.Add(PatientIdentity.Create(patientId, documentValue, firstNames, lastNames, birthDate, now));
            added++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return added;
    }

    private async Task<int> SeedAccountsAsync(SeedDocument document, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var added = 0;
        foreach (var item in document.Accounts ?? [])
        {
            var email = Email.Create(item.Email);
            var documentValue = ParseDocument(item.DocumentType, item.DocumentNumber);
            var exists = await dbContext.UserAccounts.AnyAsync(
                a => a.Email == email
                     || (EF.Property<DocumentType>(a, "_documentType") == documentValue.Type
                         && EF.Property<string>(a, "_documentNumber") == documentValue.Number),
                cancellationToken);
            if (exists)
            {
                continue;
            }

            var passwordHash = secretHasher.Hash(item.Password);
            var account = item.Role switch
            {
                nameof(UserRole.ADMIN) => UserAccount.CreateAdministrator(
                    documentValue, item.FirstNames, item.LastNames, email, RequireEstablishment(item), passwordHash, now),
                nameof(UserRole.PROFESSIONAL) => UserAccount.RegisterProfessional(
                    documentValue,
                    item.FirstNames,
                    item.LastNames,
                    email,
                    Enum.Parse<Profession>(item.Profession ?? nameof(Profession.OTHER)),
                    RequireEstablishment(item),
                    passwordHash,
                    now),
                nameof(UserRole.PATIENT) => UserAccount.RegisterPatient(
                    documentValue,
                    item.FirstNames,
                    item.LastNames,
                    email,
                    null,
                    passwordHash,
                    item.PatientId ?? throw new InvalidOperationException($"Seed patient {item.Email} requires a patientId."),
                    now),
                _ => throw new InvalidOperationException($"Unknown seed role '{item.Role}'."),
            };

            dbContext.UserAccounts.Add(account);
            added++;
        }

        return added;
    }

    private async Task<int> SeedServiceClientsAsync(SeedDocument document, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var added = 0;
        foreach (var item in document.ServiceClients ?? [])
        {
            if (await dbContext.ServiceClients.AnyAsync(c => c.ClientId == item.ClientId, cancellationToken))
            {
                continue;
            }

            dbContext.ServiceClients.Add(ServiceClient.Register(item.ClientId, secretHasher.Hash(item.ClientSecret), now));
            added++;
        }

        return added;
    }

    private static DocumentNumber ParseDocument(string documentType, string documentNumber) =>
        DocumentNumber.TryParseType(documentType, out var type)
            ? DocumentNumber.Create(type, documentNumber)
            : throw new InvalidOperationException($"Unknown seed document type '{documentType}'.");

    private static EstablishmentId RequireEstablishment(SeedAccount item) =>
        item.EstablishmentId is { } id
            ? new EstablishmentId(id)
            : throw new InvalidOperationException($"Seed account {item.Email} requires an establishmentId.");
}
