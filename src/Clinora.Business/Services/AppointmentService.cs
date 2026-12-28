using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using FluentValidation;

namespace Clinora.Business.Services;

public interface IAppointmentService
{
    /// <summary>The calendar of the given doctors. A doctor always gets only the own one.</summary>
    Task<IReadOnlyList<AppointmentDto>> GetCalendarAsync(
        DateTime fromUtc,
        DateTime toUtc,
        IReadOnlyCollection<Guid>? doctorIds = null,
        CancellationToken cancellationToken = default);

    /// <summary>Lets the calendar reject a drag or resize before saving it.</summary>
    Task<IReadOnlyList<AppointmentConflict>> CheckAsync(
        AppointmentEditModel model, CancellationToken cancellationToken = default);

    /// <summary>Free times of any doctor; says nothing about who has the other ones.</summary>
    Task<IReadOnlyList<TimeSlot>> FindFreeSlotsAsync(
        Guid doctorId, DateOnly date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an appointment or changes its time and details. A doctor may book a follow-up or a referral
    /// for a patient they have examined, and change only the own appointments.
    /// </summary>
    Task<Guid> SaveAsync(AppointmentEditModel model, CancellationToken cancellationToken = default);

    Task ConfirmAsync(Guid id, CancellationToken cancellationToken = default);

    Task CheckInAsync(Guid id, CancellationToken cancellationToken = default);

    Task CompleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    Task MarkNoShowAsync(Guid id, CancellationToken cancellationToken = default);
}

internal sealed class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<AppointmentEditModel> _validator;
    private readonly AppointmentConflictDetector _conflicts;
    private readonly TimeProvider _timeProvider;

    public AppointmentService(
        IUnitOfWorkFactory unitOfWork,
        IUserSessionContext session,
        IValidator<AppointmentEditModel> validator,
        AppointmentConflictDetector conflicts,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
        _conflicts = conflicts;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetCalendarAsync(
        DateTime fromUtc,
        DateTime toUtc,
        IReadOnlyCollection<Guid>? doctorIds = null,
        CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ViewAppointments);
        if (!_session.Has(Permission.ManageAppointments))
        {
            doctorIds = [session.DoctorId ?? Guid.Empty];
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var appointments = await work.Appointments.GetInRangeAsync(fromUtc, toUtc, doctorIds, cancellationToken);

        return appointments
            .Select(a => new AppointmentDto(
                a.Id, a.PatientId, a.Patient!.FullName, a.DoctorId, a.Doctor!.DisplayName,
                a.StartAt, a.EndAt, a.Status, a.Type, a.Reason, a.Version))
            .ToList();
    }

    public async Task<IReadOnlyList<AppointmentConflict>> CheckAsync(
        AppointmentEditModel model, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewAppointments);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        return await _conflicts.CheckAsync(
            work, model.DoctorId, model.PatientId, model.StartAt, model.EndAt, model.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<TimeSlot>> FindFreeSlotsAsync(
        Guid doctorId, DateOnly date, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewAppointments);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var doctor = await work.Repository<Doctor>()
            .FindWithAsync(d => d.Id == doctorId, cancellationToken, d => d.Department)
            ?? throw new EntityNotFoundException();
        var hours = await work.Repository<DoctorWorkingHour>()
            .ListAsync(h => h.DoctorId == doctorId, cancellationToken);

        var dayStart = ClinicTime.ToUtc(date, TimeOnly.MinValue);
        var appointments = await work.Appointments.GetInRangeAsync(
            dayStart, dayStart.AddDays(1), [doctorId], cancellationToken);
        var busy = appointments.Where(a => a.BlocksSlot).Select(a => new TimeSlot(a.StartAt, a.EndAt)).ToList();

        return SchedulingRules.FindFreeSlots(
            hours, busy, date, doctor.Department!.DefaultAppointmentMinutes,
            _timeProvider.GetUtcNow().UtcDateTime);
    }

    public async Task<Guid> SaveAsync(AppointmentEditModel model, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ViewAppointments);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        await work.Patients.RequireAsync(model.PatientId, cancellationToken);
        await work.Repository<Doctor>().RequireAsync(model.DoctorId, cancellationToken);

        Appointment appointment;
        if (model.Id is { } id)
        {
            appointment = await work.Appointments.RequireAsync(id, cancellationToken);
            EnsureMayChange(session, appointment.DoctorId);
            if (appointment.DoctorId != model.DoctorId || appointment.PatientId != model.PatientId)
            {
                _session.Demand(Permission.ManageAppointments);
            }

            work.Appointments.SetExpectedVersion(appointment, model.Version);
            if (appointment.Type != model.Type)
            {
                RefuseHandMadeSession(appointment.Type, model.Type);
            }

            var moved = appointment.StartAt != model.StartAt || appointment.EndAt != model.EndAt
                || appointment.DoctorId != model.DoctorId || appointment.PatientId != model.PatientId;
            if (moved)
            {
                // A session or consultation already points at this patient and doctor.
                var linked = await work.ClinicalRecords.AnyAsync(r => r.AppointmentId == id, cancellationToken);
                if (linked && (appointment.DoctorId != model.DoctorId || appointment.PatientId != model.PatientId))
                {
                    throw new DomainException("Muayenesi açılmış randevunun hastası veya hekimi değiştirilemez.");
                }

                await _conflicts.EnsureBookableAsync(
                    work, model.DoctorId, model.PatientId, model.StartAt, model.EndAt, id, cancellationToken);
                appointment.Reschedule(model.StartAt, model.EndAt);
                appointment.DoctorId = model.DoctorId;
                appointment.PatientId = model.PatientId;
                await MoveLinkedSessionAsync(work, appointment, cancellationToken);
            }

            appointment.Type = model.Type;
            appointment.Reason = PersonMapping.Blank(model.Reason);
        }
        else
        {
            RefuseHandMadeSession(model.Type);
            await EnsureMayBookAsync(work, session, model.PatientId, cancellationToken);
            await _conflicts.EnsureBookableAsync(
                work, model.DoctorId, model.PatientId, model.StartAt, model.EndAt, null, cancellationToken);
            appointment = new Appointment(
                model.PatientId, model.DoctorId, model.StartAt, model.EndAt, model.Type,
                PersonMapping.Blank(model.Reason));
            work.Appointments.Add(appointment);
        }

        await work.CommitAsync(cancellationToken);
        return appointment.Id;
    }

    internal static void EnsureNotInFuture(Appointment appointment, TimeProvider timeProvider)
    {
        if (DateOnly.FromDateTime(ClinicTime.ToLocal(appointment.StartAt)) > ClinicTime.Today(timeProvider))
        {
            throw new DomainException("İleri tarihli bir randevu için hasta gelmiş sayılamaz; randevu gününü bekleyin veya randevuyu bugüne alın.");
        }
    }

    public Task ConfirmAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, a => a.Confirm(), closesAppointment: false, cancellationToken);

    public Task CheckInAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(
            id,
            a =>
            {
                EnsureNotInFuture(a, _timeProvider);
                a.CheckIn();
            },
            closesAppointment: false,
            cancellationToken);

    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(id, a => a.Complete(), closesAppointment: true, cancellationToken);

    public Task CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default)
        => ChangeAsync(
            id,
            a => a.Cancel(reason),
            closesAppointment: true,
            cancellationToken,
            // The patient will not come: the session is released so another date can be booked.
            (work, plan, session) =>
            {
                plan.ReleaseSession(session.Id);
                work.Repository<Entities.Clinical.TreatmentSession>().Remove(session);
            });

    public Task MarkNoShowAsync(Guid id, CancellationToken cancellationToken = default)
        => ChangeAsync(
            id,
            a =>
            {
                // It cannot be undone, so it is only accepted once the appointment time has passed.
                if (a.StartAt > _timeProvider.GetUtcNow().UtcDateTime)
                {
                    throw new DomainException("Randevu saati gelmeden gelmedi olarak işaretlenemez.");
                }

                a.MarkNoShow();
            },
            closesAppointment: true,
            cancellationToken,
            (_, plan, session) => plan.MarkSessionMissed(session.Id));

    private async Task ChangeAsync(
        Guid id,
        Action<Appointment> change,
        bool closesAppointment,
        CancellationToken cancellationToken,
        Action<IUnitOfWork, Entities.Clinical.MultiSessionTherapyPlan, Entities.Clinical.TreatmentSession>? onSession = null)
    {
        var session = _session.Demand(Permission.ViewAppointments);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var appointment = await work.Appointments.RequireAsync(id, cancellationToken);
        EnsureMayChange(session, appointment.DoctorId);

        // A planned session is kept in step with its appointment; the front desk may cancel it or
        // record that the patient did not come, but its result is entered on the plan.
        var sessions = closesAppointment
            ? await work.Repository<Entities.Clinical.TreatmentSession>()
                .ListAsync(s => s.AppointmentId == id && s.Status == SessionStatus.Planned, cancellationToken)
            : [];
        if (sessions.Count > 0)
        {
            if (onSession is null)
            {
                throw new DomainException("Seans randevusunun sonucunu tedavi planı ekranından işleyin.");
            }

            var plan = await work.ClinicalRecords.GetWithDetailsAsync(sessions[0].TreatmentId, cancellationToken)
                as Entities.Clinical.MultiSessionTherapyPlan ?? throw new EntityNotFoundException();
            onSession(work, plan, plan.Sessions.Single(s => s.Id == sessions[0].Id));
        }

        change(appointment);

        if (appointment.Status == AppointmentStatus.Cancelled && await work.ClinicalRecords.AnyAsync(
                r => r.AppointmentId == id && r.Status != TreatmentStatus.Cancelled, cancellationToken))
        {
            throw new DomainException("Muayenesi açılmış randevu iptal edilemez; önce muayeneyi iptal edin.");
        }

        await work.CommitAsync(cancellationToken);
    }

    private void EnsureMayChange(UserSession session, Guid doctorId)
    {
        if (!_session.Has(Permission.ManageAppointments) && session.DoctorId != doctorId)
        {
            throw new AccessDeniedException("Yalnızca kendi randevularınızı değiştirebilirsiniz.");
        }
    }

    /// <summary>A follow-up or a referral comes out of an examination, so there has to be one.</summary>
    private async Task EnsureMayBookAsync(
        IUnitOfWork work, UserSession session, Guid patientId, CancellationToken cancellationToken)
    {
        if (!_session.Has(Permission.ManageAppointments) && !await work.ClinicalRecords.AnyAsync(
                r => r.PatientId == patientId && r.DoctorId == session.DoctorId
                    && r.Status != TreatmentStatus.Cancelled, cancellationToken))
        {
            throw new AccessDeniedException(
                "Yalnızca muayene ettiğiniz hastaya randevu verebilirsiniz; diğer randevuları hasta kabul verir.");
        }
    }

    /// <summary>A session appointment without a therapy plan could never be opened or closed.</summary>
    private static void RefuseHandMadeSession(params AppointmentType[] types)
    {
        if (types.Contains(AppointmentType.TherapySession))
        {
            throw new DomainException("Tedavi seansı randevusu, tedavi planındaki \"Seans Planla\" ile oluşturulur.");
        }
    }

    private static async Task MoveLinkedSessionAsync(
        IUnitOfWork work, Appointment appointment, CancellationToken cancellationToken)
    {
        var session = await work.Repository<Entities.Clinical.TreatmentSession>().FindWithAsync(
            s => s.AppointmentId == appointment.Id, cancellationToken, s => s.Plan);
        if (session is null)
        {
            return;
        }

        if (session.Plan!.DoctorId != appointment.DoctorId || session.Plan.PatientId != appointment.PatientId)
        {
            throw new DomainException("Tedavi seansının hastası veya hekimi değiştirilemez.");
        }

        session.PlannedAt = appointment.StartAt;
    }
}
