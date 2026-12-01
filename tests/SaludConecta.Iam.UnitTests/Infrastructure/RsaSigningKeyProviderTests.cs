using SaludConecta.Iam.Infrastructure.Security;

namespace SaludConecta.Iam.UnitTests.Infrastructure;

public sealed class RsaSigningKeyProviderTests
{
    [Fact]
    public void Should_GenerateAndReuseSameKey_When_KeyFileIsMissing()
    {
        var directory = TestKeys.NewTempDirectory();

        using var first = TestKeys.CreateProvider(directory);
        using var second = TestKeys.CreateProvider(directory);

        Assert.True(File.Exists(Path.Combine(directory, "signing.pem")));
        Assert.Equal(first.KeyId, second.KeyId);
    }

    [Fact]
    public void Should_Fail_When_NoKeyIsConfiguredAndGenerationIsDisabled()
    {
        var directory = TestKeys.NewTempDirectory();

        Assert.Throws<InvalidOperationException>(() => TestKeys.CreateProvider(directory, generate: false));
    }

    [Fact]
    public void Should_PublishOnlyPublicParameters_When_BuildingJwk()
    {
        using var provider = TestKeys.CreateProvider(TestKeys.NewTempDirectory());

        var jwk = provider.GetPublicJwk();

        Assert.Equal("RSA", jwk.Kty);
        Assert.Equal("sig", jwk.Use);
        Assert.Equal("RS256", jwk.Alg);
        Assert.Equal(provider.KeyId, jwk.Kid);
        Assert.Equal("AQAB", jwk.E);
        Assert.False(string.IsNullOrEmpty(jwk.N));
        Assert.DoesNotContain(typeof(PublicJsonWebKey).GetProperties(), property => property.Name is "D" or "P" or "Q");
    }
}
