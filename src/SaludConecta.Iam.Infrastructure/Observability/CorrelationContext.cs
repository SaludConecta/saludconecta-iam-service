namespace SaludConecta.Iam.Infrastructure.Observability;

/// <summary>Holds the correlation id of the current request (header X-Correlation-Id).</summary>
public interface ICorrelationContext
{
    string? CorrelationId { get; set; }
}

internal sealed class CorrelationContext : ICorrelationContext
{
    public string? CorrelationId { get; set; }
}
