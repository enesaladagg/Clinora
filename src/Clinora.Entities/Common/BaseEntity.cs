namespace Clinora.Entities.Common;

/// <summary>Root of all persisted types: identity, audit trail, soft delete and concurrency token.</summary>
public abstract class BaseEntity
{
    /// <summary>Time-ordered UUIDv7 identifier assigned by the application.</summary>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    /// <summary>Optimistic concurrency token backed by the PostgreSQL <c>xmin</c> system column.</summary>
    public uint Version { get; private set; }
}
