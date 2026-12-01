using Microsoft.Extensions.DependencyInjection;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.ValueObjects;
using SaludConecta.Iam.Infrastructure.Persistence;

namespace SaludConecta.Iam.IntegrationTests.Infrastructure;

internal static class DatabaseHelper
{
    /// <summary>Inserts a known patient without account (like Jorge in the seed) and returns its patientId.</summary>
    public static async Task<(Guid PatientId, string Dni)> AddPatientWithoutAccountAsync(this IamApiFactory factory)
    {
        var dni = TestData.NewDni();
        var patientId = Guid.NewGuid();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IamDbContext>();
        db.PatientIdentities.Add(PatientIdentity.Create(
            patientId, DocumentNumber.Create(DocumentType.DNI, dni), "Paciente", "Sin Cuenta", new DateOnly(1960, 1, 1), DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
        return (patientId, dni);
    }
}
