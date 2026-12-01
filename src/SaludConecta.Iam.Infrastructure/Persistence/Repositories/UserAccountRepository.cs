using Microsoft.EntityFrameworkCore;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Infrastructure.Persistence.Repositories;

internal sealed class UserAccountRepository(IamDbContext dbContext) : IUserAccountRepository
{
    public Task<UserAccount?> GetByIdAsync(AccountId id, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<UserAccount?> GetByEmailAsync(Email email, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.FirstOrDefaultAsync(account => account.Email == email, cancellationToken);

    public Task<UserAccount?> GetByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.FirstOrDefaultAsync(
            account => EF.Property<DocumentType>(account, "_documentType") == document.Type
                       && EF.Property<string>(account, "_documentNumber") == document.Number,
            cancellationToken);

    public Task<UserAccount?> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.FirstOrDefaultAsync(account => account.PatientId == patientId, cancellationToken);

    public Task<bool> ExistsByEmailAsync(Email email, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.AnyAsync(account => account.Email == email, cancellationToken);

    public Task<bool> ExistsByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken) =>
        dbContext.UserAccounts.AnyAsync(
            account => EF.Property<DocumentType>(account, "_documentType") == document.Type
                       && EF.Property<string>(account, "_documentNumber") == document.Number,
            cancellationToken);

    public async Task<(IReadOnlyList<UserAccount> Items, int Total)> SearchProfessionalsAsync(
        ProfessionalSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var query = dbContext.UserAccounts.AsNoTracking().Where(account => account.Role == UserRole.PROFESSIONAL);

        if (!string.IsNullOrWhiteSpace(criteria.DocumentNumber))
        {
            var document = criteria.DocumentNumber.Trim().ToUpperInvariant();
            query = query.Where(account => EF.Property<string>(account, "_documentNumber") == document);
        }

        if (criteria.EstablishmentId is { } establishmentId)
        {
            query = query.Where(account => account.EstablishmentId == establishmentId);
        }

        if (criteria.Profession is { } profession)
        {
            query = query.Where(account => account.Profession == profession);
        }

        if (criteria.Status is { } status)
        {
            query = query.Where(account => account.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(account => account.LastNames)
            .ThenBy(account => account.FirstNames)
            .ThenBy(account => account.Id)
            .Skip((criteria.Page - 1) * criteria.Size)
            .Take(criteria.Size)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void Add(UserAccount account) => dbContext.UserAccounts.Add(account);
}
