using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.Sessions;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.Application.ServiceTokens;

public sealed record IssueServiceTokenCommand(string ClientId, string ClientSecret);

/// <summary>ServiceTokenResponse (contract): not renewable, so it carries no refresh token.</summary>
public sealed record ServiceTokenResult(string AccessToken, int ExpiresIn, string Role);

/// <summary>Client credentials flow for internal calls (TS002).</summary>
public sealed class IssueServiceTokenCommandHandler(
    IServiceClientRepository serviceClients,
    ISecretHasher secretHasher,
    IAccessTokenIssuer tokenIssuer) : ICommandHandler<IssueServiceTokenCommand, ServiceTokenResult>
{
    private const string InvalidCredentials = "Credenciales de servicio inválidas.";

    public async Task<ServiceTokenResult> HandleAsync(IssueServiceTokenCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.ClientId) || string.IsNullOrEmpty(command.ClientSecret))
        {
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        var client = await serviceClients.GetByClientIdAsync(command.ClientId.Trim(), cancellationToken);
        if (client is not { IsActive: true } || !secretHasher.Verify(client.SecretHash, command.ClientSecret))
        {
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        var token = tokenIssuer.IssueForService(client.ClientId);
        return new ServiceTokenResult(token.Token, token.ExpiresInSeconds, ServiceRoles.Service);
    }
}
