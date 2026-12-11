using Clinora.Entities.Clinical;
using Clinora.Entities.Clinical.States;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;

namespace Clinora.Tests.Domain;

public sealed class TreatmentLifecycleTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Consultation_requires_diagnosis_and_findings_to_complete()
    {
        var consultation = new OutpatientConsultation();
        consultation.Start(Now);

        Assert.Throws<DomainException>(() => consultation.Complete(Now));
        consultation.DiagnosisCode = "J02.9";
        Assert.Throws<DomainException>(() => consultation.Complete(Now));
        Assert.Equal(TreatmentStatus.InProgress, consultation.Status);

        consultation.ExaminationFindings = new ExaminationFindings();
        consultation.Complete(Now);

        Assert.Equal(TreatmentStatus.Completed, consultation.Status);
        Assert.Equal(100, consultation.GetProgressPercentage());
    }

    [Fact]
    public void Consultation_cannot_be_suspended()
    {
        var consultation = new OutpatientConsultation();
        consultation.Start(Now);

        Assert.Throws<InvalidStateTransitionException>(() => consultation.Suspend("ara"));
    }

    [Theory]
    [InlineData(TreatmentStatus.Completed)]
    [InlineData(TreatmentStatus.Cancelled)]
    public void Closed_states_reject_every_transition(TreatmentStatus status)
    {
        var state = Entities.Clinical.States.TreatmentStates.For(status);

        Assert.Throws<InvalidStateTransitionException>(() => state.Start());
        Assert.Throws<InvalidStateTransitionException>(() => state.Suspend());
        Assert.Throws<InvalidStateTransitionException>(() => state.Resume());
        Assert.Throws<InvalidStateTransitionException>(() => state.Complete());
        Assert.Throws<InvalidStateTransitionException>(() => state.Cancel());
    }

    [Fact]
    public void Therapy_plan_can_be_suspended_and_resumed_with_a_reason()
    {
        var plan = new MultiSessionTherapyPlan { PlannedSessionCount = 2 };
        plan.Start(Now);

        Assert.Throws<DomainException>(() => plan.Suspend(" "));
        Assert.Equal(TreatmentStatus.InProgress, plan.Status);
        plan.Suspend("Seyahat");
        Assert.Throws<InvalidStateTransitionException>(() => plan.ScheduleSession(Now, "Egzersiz"));
        plan.Resume();

        Assert.Equal(TreatmentStatus.InProgress, plan.Status);
        Assert.Null(plan.StatusReason);
    }

    [Fact]
    public void Missed_session_is_replaceable_and_cancelled_session_counts()
    {
        var plan = new MultiSessionTherapyPlan { PlannedSessionCount = 2 };
        plan.Start(Now);
        var first = plan.ScheduleSession(Now, "Egzersiz");
        var second = plan.ScheduleSession(Now.AddDays(1), "Egzersiz");
        Assert.Throws<DomainException>(() => plan.ScheduleSession(Now.AddDays(2), "Fazla"));

        plan.CompleteSession(first.Id, Now, painScore: 4);
        plan.MarkSessionMissed(second.Id);
        Assert.Throws<DomainException>(() => plan.Complete(Now));

        var replacement = plan.ScheduleSession(Now.AddDays(3), "Egzersiz");
        Assert.Equal(3, replacement.SequenceNo);
        Assert.Equal(50, plan.GetProgressPercentage());

        plan.CancelSession(replacement.Id, "Hekim kararı");
        plan.Complete(Now.AddDays(4));

        Assert.Equal(TreatmentStatus.Completed, plan.Status);
        Assert.Equal(
            [ProcessStepState.Completed, ProcessStepState.Skipped],
            plan.GetProcessSteps().Select(s => s.State));
    }

    [Fact]
    public void Plan_can_be_shortened_to_finish_early_but_not_below_its_sessions()
    {
        var plan = new MultiSessionTherapyPlan { PlannedSessionCount = 5 };
        plan.Start(Now);
        var first = plan.ScheduleSession(Now, "Egzersiz");
        var second = plan.ScheduleSession(Now.AddDays(1), "Egzersiz");
        plan.CompleteSession(first.Id, Now, painScore: 3);
        plan.CompleteSession(second.Id, Now.AddDays(1), painScore: 1);
        Assert.Throws<DomainException>(() => plan.Complete(Now.AddDays(2)));

        Assert.Throws<DomainException>(() => plan.ChangePlannedSessionCount(1));
        Assert.Throws<DomainException>(() => plan.ChangePlannedSessionCount(MultiSessionTherapyPlan.MaxSessionCount + 1));
        plan.ChangePlannedSessionCount(2);
        plan.Complete(Now.AddDays(2));

        Assert.Equal(TreatmentStatus.Completed, plan.Status);
        Assert.Equal(100, plan.GetProgressPercentage());
    }

    [Theory]
    [InlineData(TreatmentStatus.Planned, false, false, true, new[] { TreatmentAction.Start, TreatmentAction.Cancel })]
    [InlineData(TreatmentStatus.InProgress, false, true, true, new[] { TreatmentAction.Suspend, TreatmentAction.Complete, TreatmentAction.Cancel })]
    [InlineData(TreatmentStatus.Suspended, false, false, false, new[] { TreatmentAction.Resume, TreatmentAction.Cancel })]
    [InlineData(TreatmentStatus.Completed, true, false, false, new TreatmentAction[0])]
    [InlineData(TreatmentStatus.Cancelled, true, false, false, new TreatmentAction[0])]
    public void Each_state_knows_what_it_allows(
        TreatmentStatus status, bool closed, bool clinicalWork, bool scheduling, TreatmentAction[] actions)
    {
        var state = TreatmentStates.For(status);

        Assert.Equal(closed, state.IsClosed);
        Assert.Equal(clinicalWork, state.AllowsClinicalWork);
        Assert.Equal(scheduling, state.AllowsScheduling);
        Assert.Equal(actions.Order(), Enum.GetValues<TreatmentAction>().Where(state.Allows).Order());
        Assert.False(string.IsNullOrWhiteSpace(state.Caption));
    }

    [Fact]
    public void A_consultation_cannot_be_suspended_even_while_running()
    {
        var consultation = new OutpatientConsultation();
        consultation.Start(Now);

        Assert.True(consultation.State.Allows(TreatmentAction.Suspend));
        Assert.False(consultation.CanPerform(TreatmentAction.Suspend));
        Assert.True(new MultiSessionTherapyPlan { PlannedSessionCount = 1 }.CanPerform(TreatmentAction.Start));
    }

    [Fact]
    public void Plan_with_no_completed_session_cannot_be_completed()


    {
        var plan = new MultiSessionTherapyPlan { PlannedSessionCount = 1 };
        plan.Start(Now);
        var session = plan.ScheduleSession(Now, "Egzersiz");
        plan.CancelSession(session.Id, "İptal");

        Assert.Throws<DomainException>(() => plan.Complete(Now));
    }

    [Fact]
    public void Prescription_requires_an_open_record_and_rejects_duplicates()
    {
        var consultation = new OutpatientConsultation();
        Assert.Throws<InvalidStateTransitionException>(() => consultation.IssuePrescription(Now));

        consultation.Start(Now);
        var prescription = consultation.IssuePrescription(Now);
        var medicationId = Guid.NewGuid();
        prescription.AddItem(medicationId, "1 tablet", "Günde 2 kez", 5);

        Assert.Throws<DomainException>(() => prescription.AddItem(medicationId, "1 tablet", "Günde 2 kez", 5));
        Assert.Throws<DomainException>(() => prescription.AddItem(Guid.NewGuid(), "1 tablet", "Günde 1 kez", 0));
    }
}
