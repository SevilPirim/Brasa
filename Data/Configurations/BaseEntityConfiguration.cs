// File: Data/Configurations/BaseEntityConfiguration.cs
using Brasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brasa.Data.Configurations;

/// <summary>
/// Shared base EF Core configuration mapping primary key, audit timestamps, and rowversion concurrency token.
/// </summary>
/// <typeparam name="TEntity">Concrete entity inheriting <see cref="BaseEntity"/>.</typeparam>
public abstract class BaseEntityConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
    where TEntity : BaseEntity
{
    /// <summary>
    /// Configures common <see cref="BaseEntity"/> columns and delegates entity-specific mapping.
    /// </summary>
    public void Configure(EntityTypeBuilder<TEntity> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.Property(e => e.UpdatedAtUtc)
            .IsRequired(false);

        builder.Property(e => e.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        ConfigureEntity(builder);
    }

    /// <summary>
    /// Applies entity-specific properties, relationships, indexes, and constraints.
    /// </summary>
    protected abstract void ConfigureEntity(EntityTypeBuilder<TEntity> builder);
}
