namespace SaludConecta.Iam.Domain.Model;

/// <summary>Internal service allowed to obtain service tokens (client credentials).</summary>
public sealed class ServiceClient
{
    private ServiceClient()
    {
        // Required by EF Core.
    }

    public string ClientId { get; private set; } = string.Empty;

    public string SecretHash { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static ServiceClient Register(string clientId, string secretHash, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(secretHash);
        return new ServiceClient
        {
            ClientId = clientId.Trim(),
            SecretHash = secretHash,
            IsActive = true,
            CreatedAt = now,
        };
    }
}
