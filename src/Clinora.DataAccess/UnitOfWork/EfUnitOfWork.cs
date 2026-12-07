using Clinora.DataAccess.Context;
using Clinora.DataAccess.Repositories;
using Clinora.Entities.Common;
using Microsoft.EntityFrameworkCore;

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

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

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
