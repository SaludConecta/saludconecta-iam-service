using System.Text.Json;
using System.Text.RegularExpressions;

namespace SaludConecta.Iam.Infrastructure.Messaging;

/// <summary>Common envelope of every integration event (events/events.md).</summary>
public sealed record EventEnvelope(
    Guid EventId,
    string EventType,
    int Version,
    DateTimeOffset OccurredAt,
    string CorrelationId,
    string Producer,
    JsonElement Payload);

internal static partial class EventNaming
{
    public const string Producer = "iam-service";

    /// <summary>"ProfessionalDeactivatedEvent" → "professional-deactivated".</summary>
    public static string ToRoutingKey(string eventType)
    {
        var name = eventType.EndsWith("Event", StringComparison.Ordinal) ? eventType[..^"Event".Length] : eventType;
        return UpperCase().Replace(name, match => (match.Index > 0 ? "-" : string.Empty) + match.Value.ToLowerInvariant());
    }

    [GeneratedRegex("[A-Z]")]
    private static partial Regex UpperCase();
}
