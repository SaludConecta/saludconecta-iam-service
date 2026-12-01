using Microsoft.EntityFrameworkCore;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Domain.ValueObjects;

namespace SaludConecta.Iam.Infrastructure.Persistence.Repositories;

internal sealed class EstablishmentRepository(IamDbContext dbContext) : IEstablishmentRepository
{
    public Task<Establishment?> GetByIdAsync(EstablishmentId id, CancellationToken cancellationToken) =>
        dbContext.Establishments.FirstOrDefaultAsync(establishment => establishment.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Establishment>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Establishments.AsNoTracking().OrderBy(establishment => establishment.Name).ToListAsync(cancellationToken);

    public void Add(Establishment establishment) => dbContext.Establishments.Add(establishment);
}

internal sealed class PatientIdentityRepository(IamDbContext dbContext) : IPatientIdentityRepository
{
    public Task<PatientIdentity?> GetByIdAsync(Guid patientId, CancellationToken cancellationToken) =>
        dbContext.PatientIdentities.FirstOrDefaultAsync(identity => identity.PatientId == patientId, cancellationToken);

    public Task<PatientIdentity?> GetByDocumentAsync(DocumentNumber document, CancellationToken cancellationToken) =>
        dbContext.PatientIdentities.FirstOrDefaultAsync(
            identity => EF.Property<DocumentType>(identity, "_documentType") == document.Type
                        && EF.Property<string>(identity, "_documentNumber") == document.Number,
            cancellationToken);

    public void Add(PatientIdentity identity) => dbContext.PatientIdentities.Add(identity);
}

internal sealed class ServiceClientRepository(IamDbContext dbContext) : IServiceClientRepository
{
    public Task<ServiceClient?> GetByClientIdAsync(string clientId, CancellationToken cancellationToken) =>
        dbContext.ServiceClients.FirstOrDefaultAsync(client => client.ClientId == clientId, cancellationToken);

    public void Add(ServiceClient client) => dbContext.ServiceClients.Add(client);
}
