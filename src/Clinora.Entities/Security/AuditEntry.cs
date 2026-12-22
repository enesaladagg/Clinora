using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Entities.Security;

/// <summary>
/// One line of the activity log: who (<see cref="BaseEntity.CreatedBy"/>) did what, when. It names the
/// changed fields but never their values, so the log itself does not become a copy of medical data.
/// </summary>
public sealed class AuditEntry : BaseEntity
{
    public const int DetailLength = 500;

    private AuditEntry()
    {
    }

    public AuditEntry(AuditAction action, string subject, Guid? subjectId = null, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        Action = action;
        Subject = subject;
        SubjectId = subjectId;
        Detail = detail is { Length: > DetailLength } ? detail[..DetailLength] : detail;
    }

    public AuditAction Action { get; private set; }

    /// <summary>Type name of the entity, e.g. "Patient".</summary>
    public string Subject { get; private set; } = string.Empty;

    public Guid? SubjectId { get; private set; }

    public string? Detail { get; private set; }
}
