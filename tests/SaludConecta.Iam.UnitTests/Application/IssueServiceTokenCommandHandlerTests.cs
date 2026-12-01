using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Application.ServiceTokens;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;

namespace SaludConecta.Iam.UnitTests.Application;

public sealed class IssueServiceTokenCommandHandlerTests
{
    private readonly Mock<IServiceClientRepository> _clients = new();
    private readonly Mock<ISecretHasher> _hasher = new();
    private readonly Mock<IAccessTokenIssuer> _issuer = new();
    private readonly IssueServiceTokenCommandHandler _handler;

    public IssueServiceTokenCommandHandlerTests()
    {
        _handler = new IssueServiceTokenCommandHandler(_clients.Object, _hasher.Object, _issuer.Object);
        _clients.Setup(c => c.GetByClientIdAsync("consent-service", It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceClient.Register("consent-service", "secret-hash", DateTimeOffset.UtcNow));
        _issuer.Setup(i => i.IssueForService("consent-service")).Returns(new IssuedAccessToken("jwt", 600));
    }

    [Fact]
    public async Task Should_ReturnServiceToken_When_CredentialsAreValid()
    {
        _hasher.Setup(h => h.Verify("secret-hash", "local-consent-secret")).Returns(true);

        var result = await _handler.HandleAsync(new IssueServiceTokenCommand("consent-service", "local-consent-secret"), CancellationToken.None);

        Assert.Equal("jwt", result.AccessToken);
        Assert.Equal(600, result.ExpiresIn);
        Assert.Equal("SERVICE", result.Role);
    }

    [Fact]
    public async Task Should_ThrowAuthenticationFailed_When_SecretIsWrong()
    {
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _handler.HandleAsync(new IssueServiceTokenCommand("consent-service", "wrong"), CancellationToken.None));
        _issuer.Verify(i => i.IssueForService(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Should_ThrowAuthenticationFailed_When_ClientIsUnknown()
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _handler.HandleAsync(new IssueServiceTokenCommand("unknown", "secret"), CancellationToken.None));
    }
}
