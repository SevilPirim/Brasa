// File: Data/Configurations/AuditLogConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Fluent configuration for <see cref="AuditLog"/>.
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.Property(al => al.UserId)
            .IsRequired(false);

        builder.Property(al => al.UserName)
            .IsRequired()
            .HasMaxLength(160);

        builder.Property(al => al.Role)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(al => al.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.EntityName)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(al => al.EntityId)
            .HasMaxLength(64);

        builder.Property(al => al.DetailsJson)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(al => al.Ip)
            .HasMaxLength(64);

        builder.Property(al => al.CreatedAtUtc)
            .HasColumnType("datetime2(3)")
            .IsRequired();

        // SetNull preserves historical compliance logs even if an admin/customer user is later hard-deleted.
        builder.HasOne(al => al.User)
            .WithMany()
            .HasForeignKey(al => al.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(al => al.CreatedAtUtc)
            .HasDatabaseName("IX_AuditLogs_CreatedAtUtc");

        builder.HasIndex(al => al.UserId)
            .HasDatabaseName("IX_AuditLogs_UserId");

        builder.HasIndex(al => new { al.EntityName, al.EntityId })
            .HasDatabaseName("IX_AuditLogs_EntityName_EntityId");

        builder.HasIndex(al => al.Action)
            .HasDatabaseName("IX_AuditLogs_Action");
    }
}
