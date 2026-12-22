using Clinora.Business.Services;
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
    }

    protected override string HeaderHint => "Yapılan işlemi ve hastanın durumunu kaydedin";

    protected override string SavedText => "Seans sonucu kaydedildi";

    private void OnSave(object? sender, EventArgs e)
    {
        int? pain = spinPain.EditValue is null ? null : Convert.ToInt32(spinPain.EditValue);
        var notes = memoNotes.Text;
        Save(errorProvider, new Dictionary<string, Control>(), cancellationToken =>
            _treatments.CompleteSessionAsync(_target.PlanId, _target.SessionId, pain, notes, cancellationToken));
    }
}
