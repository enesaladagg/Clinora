namespace Clinora.Entities.Common;

/// <summary>Identity of the signed-in user, used for audit columns.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
