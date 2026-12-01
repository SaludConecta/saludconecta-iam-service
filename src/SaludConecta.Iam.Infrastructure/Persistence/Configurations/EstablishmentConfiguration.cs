using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludConecta.Iam.Domain.Model;

namespace SaludConecta.Iam.Infrastructure.Persistence.Configurations;

internal sealed class EstablishmentConfiguration : IEntityTypeConfiguration<Establishment>
{
    public void Configure(EntityTypeBuilder<Establishment> builder)
    {
        builder.ToTable("establishments");
        builder.HasKey(establishment => establishment.Id);
        builder.Property(establishment => establishment.Id).HasConversion(ValueConverters.EstablishmentId).ValueGeneratedNever();
        builder.Property(establishment => establishment.Name).HasMaxLength(200).IsRequired();
        builder.Property(establishment => establishment.Level).HasMaxLength(10).IsRequired();
        builder.Property(establishment => establishment.District).HasMaxLength(100);
    }
}
