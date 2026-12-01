using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Infrastructure.Persistence;

internal static class ValueConverters
{
    public static readonly ValueConverter<AccountId, Guid> AccountId = new(id => id.Value, value => new AccountId(value));

    public static readonly ValueConverter<SessionId, Guid> SessionId = new(id => id.Value, value => new SessionId(value));

    public static readonly ValueConverter<EstablishmentId, Guid> EstablishmentId =
        new(id => id.Value, value => new EstablishmentId(value));

    public static readonly ValueConverter<Email, string> Email = new(email => email.Value, value => Domain.ValueObjects.Email.Rehydrate(value));
}
