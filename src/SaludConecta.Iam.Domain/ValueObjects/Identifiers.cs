namespace SaludConecta.Iam.Domain.ValueObjects;

public readonly record struct AccountId(Guid Value)
{
    public static AccountId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct SessionId(Guid Value)
{
    public static SessionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct EstablishmentId(Guid Value)
{
    public override string ToString() => Value.ToString();
}
