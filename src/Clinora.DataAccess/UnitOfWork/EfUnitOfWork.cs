using Clinora.DataAccess.Context;
using Clinora.DataAccess.Repositories;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Clinora.DataAccess.UnitOfWork;

internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ClinicDbContext _context;
    private readonly Dictionary<Type, object> _repositories = [];
    private IPatientRepository? _patients;
    private IAppointmentRepository? _appointments;
    private IClinicalRecordRepository? _clinicalRecords;

    public EfUnitOfWork(ClinicDbContext context) => _context = context;

    public IPatientRepository Patients => _patients ??= new PatientRepository(_context);

    public IAppointmentRepository Appointments => _appointments ??= new AppointmentRepository(_context);

    public IClinicalRecordRepository ClinicalRecords => _clinicalRecords ??= new ClinicalRecordRepository(_context);

    public IRepository<TEntity> Repository<TEntity>()
        where TEntity : BaseEntity
    {
        if (!_repositories.TryGetValue(typeof(TEntity), out var repository))
        {
            repository = new EfRepository<TEntity>(_context);
            _repositories.Add(typeof(TEntity), repository);
        }

        return (IRepository<TEntity>)repository;
    }

    /// <summary>Saves, turning database errors into messages the user can act on.</summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                "Kayıt başka bir işlem tarafından değiştirildi. Yenileyip tekrar deneyin.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgres
                                                  && Translate(postgres) is { } message)
        {
            throw new DomainException(message, exception);
        }
    }

    private static string? Translate(PostgresException postgres) => postgres.SqlState switch
    {
        PostgresErrorCodes.ExclusionViolation when postgres.ConstraintName == "ex_appointments_patient_overlap"
            => "Hastanın bu saatte başka bir randevusu var.",
        PostgresErrorCodes.ExclusionViolation => "Doktorun bu saatte başka bir randevusu var.",
        PostgresErrorCodes.UniqueViolation => "Aynı bilgilerle bir kayıt zaten var.",
        PostgresErrorCodes.ForeignKeyViolation => "Kayıt başka kayıtlarla bağlantılı olduğu için bu işlem yapılamaz.",
        PostgresErrorCodes.CheckViolation => "Girilen değerlerden biri izin verilen aralıkta değil.",
        _ => null,
    };

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        // Disposing an uncommitted transaction rolls it back.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        await operation(cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();
}

internal sealed class EfUnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IDbContextFactory<ClinicDbContext> _contextFactory;

    public EfUnitOfWorkFactory(IDbContextFactory<ClinicDbContext> contextFactory) => _contextFactory = contextFactory;

    public async Task<IUnitOfWork> CreateAsync(CancellationToken cancellationToken = default)
        => new EfUnitOfWork(await _contextFactory.CreateDbContextAsync(cancellationToken));
}
