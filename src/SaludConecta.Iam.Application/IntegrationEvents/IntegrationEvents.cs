namespace SaludConecta.Iam.Application.IntegrationEvents;

/// <summary>
/// Event published to other bounded contexts through the outbox.
/// The payload carries only identifiers and metadata (see events/events.md).
/// </summary>
public interface IIntegrationEvent
{
    int Version => 1;
}

public sealed record PatientRegisteredEvent(Guid AccountId, Guid PatientId) : IIntegrationEvent;

public sealed record ProfessionalRegisteredEvent(Guid AccountId, Guid EstablishmentId) : IIntegrationEvent;

public sealed record ProfessionalDeactivatedEvent(Guid AccountId, Guid EstablishmentId, DateTimeOffset DeactivatedAt) : IIntegrationEvent;
