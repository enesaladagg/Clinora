using Clinora.Entities.Exceptions;

namespace Clinora.Business.Common;

public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException()
        : base("Kayıt bulunamadı. Silinmiş olabilir; listeyi yenileyin.")
    {
    }

    public EntityNotFoundException(string message)
        : base(message)
    {
    }

    public EntityNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class AccessDeniedException : DomainException
{
    public AccessDeniedException()
        : base("Bu işlem için yetkiniz yok.")
    {
    }

    public AccessDeniedException(string message)
        : base(message)
    {
    }

    public AccessDeniedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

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
