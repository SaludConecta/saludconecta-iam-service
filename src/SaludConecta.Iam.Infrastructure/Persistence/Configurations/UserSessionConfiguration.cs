using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SaludConecta.Iam.Domain.Model;

namespace SaludConecta.Iam.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).HasConversion(ValueConverters.SessionId).ValueGeneratedNever();
        builder.Property(session => session.AccountId).HasConversion(ValueConverters.AccountId).IsRequired();
        builder.Property(session => session.RefreshTokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(session => session.RefreshTokenHash).IsUnique();
        builder.Property(session => session.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(session => new { session.AccountId, session.Status });

        builder.HasOne<UserAccount>().WithMany().HasForeignKey(session => session.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
