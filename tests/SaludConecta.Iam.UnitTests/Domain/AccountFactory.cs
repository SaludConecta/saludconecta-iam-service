using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.UnitTests.Domain;

internal static class AccountFactory
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);
    public static readonly EstablishmentId SantaRosa = new(Guid.Parse("11111111-0000-0000-0000-000000000001"));

    public static UserAccount Patient(string document = "70000001", string email = "rosa@demo.pe") =>
        UserAccount.RegisterPatient(
            DocumentNumber.Create(DocumentType.DNI, document),
            "Rosa",
            "Huamán",
            Email.Create(email),
            null,
            "hash",
            Guid.NewGuid(),
            Now);

    public static UserAccount Professional(string document = "40000002", string email = "luis@demo.pe") =>
        UserAccount.RegisterProfessional(
            DocumentNumber.Create(DocumentType.DNI, document),
            "Luis",
            "Mendoza",
            Email.Create(email),
            Profession.PHYSICIAN,
            SantaRosa,
            "hash",
            Now);
}
