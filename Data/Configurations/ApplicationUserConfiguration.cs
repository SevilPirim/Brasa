// File: Data/Configurations/ApplicationUserConfiguration.cs
using Brasa.Domain.Entities;
using Brasa.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="ApplicationUser"/> extensions on AspNetUsers.
/// </summary>
public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("AspNetUsers", t =>
        {
            t.HasCheckConstraint("CK_AspNetUsers_Language", "[Language] IN ('En','Az')");
        });

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(u => u.Language)
            .HasConversion<string>()
            .HasMaxLength(8)
            .IsRequired()
            .HasDefaultValue(Language.En);

        builder.Property(u => u.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(u => u.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("GETUTCDATE()")
            .IsRequired();

        builder.Property(u => u.LastLoginUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired(false);

        builder.Property(u => u.AvatarUrl)
            .HasMaxLength(500);

        builder.HasIndex(u => u.IsActive)
            .HasDatabaseName("IX_AspNetUsers_IsActive");
    }
}
