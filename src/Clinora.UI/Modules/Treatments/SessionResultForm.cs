using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class SessionResultForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly SessionTarget _target;

    public SessionResultForm(ITreatmentService treatments, ExceptionPresenter presenter, SessionTarget target)
    {
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        Attach(presenter);
        // "Not asked" is not "no pain".
        spinPain.EditValue = null;

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        AcceptButton = btnSave;
    }

    protected override string HeaderHint => "Yapılan işlemi ve hastanın durumunu kaydedin";

    protected override string SavedText => "Seans sonucu kaydedildi";

    protected override bool NamesPatient => true;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var plan = await _treatments.GetAsync(_target.PlanId, cancellationToken);
        ShowPatient(plan);
        var session = plan.Sessions.First(s => s.Id == _target.SessionId);
        SetHint($"{session.SequenceNo}. seans: {session.ProcedureName}, {ClinicTime.ToLocal(session.PlannedAt):dd.MM.yyyy HH:mm}");
    }

    private void OnSave(object? sender, EventArgs e)
    {
        int? pain = spinPain.EditValue is null ? null : Convert.ToInt32(spinPain.EditValue);
        var notes = memoNotes.Text;
        Save(errorProvider, new Dictionary<string, Control>(), cancellationToken =>
            _treatments.CompleteSessionAsync(_target.PlanId, _target.SessionId, pain, notes, cancellationToken));
    }
}
