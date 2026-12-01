namespace SaludConecta.Iam.Infrastructure.Seed;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }

    /// <summary>Path to seed/users.json (absolute or relative to the content root).</summary>
    public string? Path { get; set; }
}

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool MigrateOnStartup { get; set; }
}
