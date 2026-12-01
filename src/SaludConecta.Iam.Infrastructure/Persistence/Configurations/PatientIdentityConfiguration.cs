using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;

namespace SaludConecta.Iam.Infrastructure.Persistence.Configurations;

internal sealed class PatientIdentityConfiguration : IEntityTypeConfiguration<PatientIdentity>
{
    public void Configure(EntityTypeBuilder<PatientIdentity> builder)
    {
        builder.ToTable("patient_identities");
        builder.HasKey(identity => identity.PatientId);
        builder.Property(identity => identity.PatientId).ValueGeneratedNever();
        builder.Property<DocumentType>("_documentType").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property<string>("_documentNumber").HasMaxLength(20).IsRequired();
        builder.HasIndex("_documentType", "_documentNumber").IsUnique();
        builder.Ignore(identity => identity.Document);
        builder.Ignore(identity => identity.FullName);
        builder.Property(identity => identity.FirstNames).HasMaxLength(100).IsRequired();
        builder.Property(identity => identity.LastNames).HasMaxLength(100).IsRequired();
    }
}
