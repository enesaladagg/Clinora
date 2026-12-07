namespace Clinora.Entities.Exceptions;

/// <summary>An operation that is not allowed in the current lifecycle state.</summary>
public sealed class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException()
    {
    }

    public InvalidStateTransitionException(string message)
        : base(message)
    {
    }

    public InvalidStateTransitionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
