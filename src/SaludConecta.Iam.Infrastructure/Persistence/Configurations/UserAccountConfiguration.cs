using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludConecta.Iam.Domain.Enums;
using SaludConecta.Iam.Domain.Model;

namespace SaludConecta.Iam.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).HasConversion(ValueConverters.AccountId).ValueGeneratedNever();

        builder.Property<DocumentType>("_documentType").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property<string>("_documentNumber").HasMaxLength(20).IsRequired();
        builder.HasIndex("_documentType", "_documentNumber").IsUnique();
        builder.Ignore(account => account.Document);
        builder.Ignore(account => account.FullName);
        builder.Ignore(account => account.IsInactive);

        builder.Property(account => account.FirstNames).HasMaxLength(100).IsRequired();
        builder.Property(account => account.LastNames).HasMaxLength(100).IsRequired();
        builder.Property(account => account.Email).HasConversion(ValueConverters.Email).HasMaxLength(254).IsRequired();
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.Phone).HasMaxLength(20);
        builder.Property(account => account.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(account => account.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(account => account.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(account => account.Profession).HasConversion<string>().HasMaxLength(30);
        builder.Property(account => account.EstablishmentId).HasConversion(ValueConverters.EstablishmentId);
        builder.HasIndex(account => account.EstablishmentId);
        builder.Property(account => account.PatientId);
        builder.HasIndex(account => account.PatientId).IsUnique();
        builder.Property(account => account.DeactivationReason).HasMaxLength(500);

        builder.HasOne<Establishment>().WithMany().HasForeignKey(account => account.EstablishmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PatientIdentity>().WithMany().HasForeignKey(account => account.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
