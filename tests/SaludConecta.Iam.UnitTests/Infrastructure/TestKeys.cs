using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SaludConecta.Iam.Infrastructure.Security;

namespace SaludConecta.Iam.UnitTests.Infrastructure;

internal static class TestKeys
{
    public static RsaSigningKeyProvider CreateProvider(string directory, bool generate = true) =>
        new(
            Options.Create(new JwtOptions
            {
                SigningKeyPath = Path.Combine(directory, "signing.pem"),
                GenerateSigningKeyIfMissing = generate,
            }),
            new FakeHostEnvironment(directory),
            NullLogger<RsaSigningKeyProvider>.Instance);

    public static string NewTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "iam-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class FakeHostEnvironment(string contentRoot) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "tests";

        public string ContentRootPath { get; set; } = contentRoot;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
