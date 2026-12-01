using Moq;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Application;

internal static class SessionTestDoubles
{
    public static Mock<IAccessTokenIssuer> TokenIssuer()
    {
        var issuer = new Mock<IAccessTokenIssuer>();
        issuer.Setup(i => i.IssueForAccount(It.IsAny<UserAccount>(), It.IsAny<SessionId>())).Returns(new IssuedAccessToken("access-jwt", 600));
        return issuer;
    }

    public static Mock<IRefreshTokenGenerator> RefreshTokens()
    {
        var generator = new Mock<IRefreshTokenGenerator>();
        var counter = 0;
        generator.Setup(g => g.Generate()).Returns(() =>
        {
            counter++;
            return new GeneratedRefreshToken($"refresh-{counter}", $"hash-{counter}");
        });
        generator.Setup(g => g.Hash(It.IsAny<string>())).Returns<string>(value => "hash-of-" + value);
        return generator;
    }
}
