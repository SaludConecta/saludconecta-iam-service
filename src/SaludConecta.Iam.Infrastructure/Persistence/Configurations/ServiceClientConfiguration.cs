using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludConecta.Iam.Domain.Model;

namespace SaludConecta.Iam.Infrastructure.Persistence.Configurations;

internal sealed class ServiceClientConfiguration : IEntityTypeConfiguration<ServiceClient>
{
    public void Configure(EntityTypeBuilder<ServiceClient> builder)
    {
        builder.ToTable("service_clients");
        builder.HasKey(client => client.ClientId);
        builder.Property(client => client.ClientId).HasMaxLength(100);
        builder.Property(client => client.SecretHash).HasMaxLength(500).IsRequired();
    }
}
