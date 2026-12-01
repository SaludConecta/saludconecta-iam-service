namespace SaludConecta.Iam.IntegrationTests.Infrastructure;

internal static class TestData
{
    /// <summary>Random DNI outside the seed ranges (4xxxxxxx and 7xxxxxxx).</summary>
    public static string NewDni() => "8" + Random.Shared.Next(0, 10_000_000).ToString("D7", System.Globalization.CultureInfo.InvariantCulture);

    public static string NewEmail(string prefix = "user") => $"{prefix}.{Guid.NewGuid():N}@test.saludconecta.pe";
}
