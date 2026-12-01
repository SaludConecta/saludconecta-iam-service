using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.Application.Establishments;

public sealed record EstablishmentView(Guid EstablishmentId, string Name, string Level, string? District);

public sealed record EstablishmentSummaryView(Guid EstablishmentId, string Name);

public sealed record ListEstablishmentsQuery;

/// <summary>US004: establishments of the network (catalog loaded from the seed).</summary>
public sealed class ListEstablishmentsQueryHandler(IEstablishmentRepository establishments)
    : IQueryHandler<ListEstablishmentsQuery, IReadOnlyList<EstablishmentView>>
{
    public async Task<IReadOnlyList<EstablishmentView>> HandleAsync(ListEstablishmentsQuery query, CancellationToken cancellationToken)
    {
        var items = await establishments.ListAsync(cancellationToken);
        return items.Select(e => new EstablishmentView(e.Id.Value, e.Name, e.Level, e.District)).ToList();
    }
}
