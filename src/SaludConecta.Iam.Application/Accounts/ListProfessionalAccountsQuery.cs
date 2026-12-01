using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Common;
using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Application.Accounts;

/// <summary>Filters of GET /professional-accounts. <see cref="Page"/> is 1-based.</summary>
public sealed record ListProfessionalAccountsQuery(
    string? Document,
    Guid? EstablishmentId,
    string? Profession,
    string? Status,
    int? Page,
    int? Size);

/// <summary>US004/US005: list and search professional accounts (ADMIN).</summary>
public sealed class ListProfessionalAccountsQueryHandler(
    IUserAccountRepository accounts,
    IEstablishmentRepository establishments,
    TimeProvider timeProvider) : IQueryHandler<ListProfessionalAccountsQuery, PageView<ProfessionalAccountView>>
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;

    public async Task<PageView<ProfessionalAccountView>> HandleAsync(ListProfessionalAccountsQuery query, CancellationToken cancellationToken)
    {
        var errors = new ValidationCollector();
        Profession? profession = null;
        if (!string.IsNullOrEmpty(query.Profession))
        {
            if (EnumName.TryParse<Profession>(query.Profession, out var parsed))
            {
                profession = parsed;
            }
            else
            {
                errors.Add("profession", "Profesión no válida");
            }
        }

        AccountStatus? status = null;
        if (!string.IsNullOrEmpty(query.Status))
        {
            if (EnumName.TryParse<AccountStatus>(query.Status, out var parsed))
            {
                status = parsed;
            }
            else
            {
                errors.Add("status", "Estado no válido (ACTIVE, LOCKED o INACTIVE)");
            }
        }

        var page = query.Page ?? 1;
        var size = query.Size ?? DefaultSize;
        if (page < 1)
        {
            errors.Add("page", "La página empieza en 1");
        }

        if (size is < 1 or > MaxSize)
        {
            errors.Add("size", $"El tamaño de página debe estar entre 1 y {MaxSize}");
        }

        errors.ThrowIfAny();

        var criteria = new ProfessionalSearchCriteria(
            query.Document,
            query.EstablishmentId is { } id ? new EstablishmentId(id) : null,
            profession,
            status,
            page,
            size);
        var (items, total) = await accounts.SearchProfessionalsAsync(criteria, cancellationToken);
        var catalog = (await establishments.ListAsync(cancellationToken)).ToDictionary(e => e.Id);
        var now = timeProvider.GetUtcNow();

        return new PageView<ProfessionalAccountView>(
            items.Select(account => ProfessionalAccountMapper.ToView(account, catalog, now)).ToList(),
            page,
            size,
            total);
    }
}
