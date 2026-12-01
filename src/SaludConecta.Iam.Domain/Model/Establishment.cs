using SaludConecta.Iam.Domain.Common;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Domain.Model;

/// <summary>Health establishment of the network (catalog).</summary>
public sealed class Establishment
{
    private Establishment()
    {
        // Required by EF Core.
    }

    public EstablishmentId Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Level { get; private set; } = string.Empty;

    public string? District { get; private set; }

    public static Establishment Create(EstablishmentId id, string? name, string? level, string? district) => new()
    {
        Id = id,
        Name = Guard.RequiredText(name, "name", "Ingrese el nombre del establecimiento", 200),
        Level = Guard.RequiredText(level, "level", "Ingrese el nivel del establecimiento", 10),
        District = string.IsNullOrWhiteSpace(district) ? null : district.Trim(),
    };

    public void Update(string? name, string? level, string? district)
    {
        Name = Guard.RequiredText(name, "name", "Ingrese el nombre del establecimiento", 200);
        Level = Guard.RequiredText(level, "level", "Ingrese el nivel del establecimiento", 10);
        District = string.IsNullOrWhiteSpace(district) ? null : district.Trim();
    }
}
