using Auth.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infrastructure.Configurations;

internal sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> builder)
    {
        builder.ToTable("LoginAttempts", "auth");

        builder.HasKey(loginAttempt => loginAttempt.Id);

        builder.Property(loginAttempt => loginAttempt.Id)
            .HasConversion(
                id => id.Value,
                value => new LoginAttemptId(value))
            .ValueGeneratedNever();

        builder.Property(loginAttempt => loginAttempt.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(loginAttempt => loginAttempt.IsSuccessful)
            .IsRequired();

        builder.Property(loginAttempt => loginAttempt.AttemptedAt)
            .IsRequired();

        builder.Property(loginAttempt => loginAttempt.CreatedAt)
            .IsRequired();

        builder.HasIndex(loginAttempt => new { loginAttempt.Email, loginAttempt.AttemptedAt })
            .HasDatabaseName("IX_LoginAttempts_Email_AttemptedAt");

        builder.HasIndex(loginAttempt => new { loginAttempt.Email, loginAttempt.IsSuccessful, loginAttempt.AttemptedAt })
            .HasDatabaseName("IX_LoginAttempts_Email_IsSuccessful_AttemptedAt");
    }
}