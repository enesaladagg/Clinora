namespace Clinora.Entities.Exceptions;

/// <summary>Someone else saved the same record first; the user should reload and try again.</summary>
public sealed class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException()
        : base("Kayıt başka bir işlem tarafından değiştirildi. Yenileyip tekrar deneyin.")
    {
    }

    public ConcurrencyConflictException(string message)
        : base(message)
    {
    }

    public ConcurrencyConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
