// File: Domain/Entities/BaseEntity.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace Brasa.Domain.Entities;

/// <summary>
/// Base persistence entity providing primary key, UTC audit timestamps, and optimistic concurrency token.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>Primary surrogate identifier.</summary>
    [Key]
    public int Id { get; set; }

    /// <summary>UTC timestamp when the record was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when the record was last modified, if ever.</summary>
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>SQL Server rowversion token for optimistic concurrency control.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
