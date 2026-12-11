// File: Domain/Entities/ISoftDeletable.cs
using System;

namespace Brasa.Domain.Entities;

/// <summary>
/// Marker contract for entities supporting soft deletion and global EF Core query filtering.
/// </summary>
public interface ISoftDeletable
{
    /// <summary>Indicates whether the entity has been soft-deleted.</summary>
    bool IsDeleted { get; set; }

    /// <summary>UTC timestamp when the entity was soft-deleted, if applicable.</summary>
    DateTime? DeletedAtUtc { get; set; }
}
