using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Chooses laboratory tests from the fixed list, grouped the way a laboratory form is.</summary>
public partial class LabOrderForm : BaseEditForm
{
    private readonly ILabService _laboratory;
    private readonly ITreatmentService _treatments;
    private readonly TreatmentTarget _target;

    public LabOrderForm(
        ILabService laboratory, ITreatmentService treatments, ExceptionPresenter presenter, TreatmentTarget target)
    {
        _laboratory = laboratory;
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        viewTests.OptionsBehavior.Editable = false;
        viewTests.OptionsBehavior.AutoExpandAllGroups = true;
        viewTests.OptionsSelection.MultiSelect = true;
        viewTests.OptionsSelection.MultiSelectMode = GridMultiSelectMode.CheckBoxRowSelect;
        viewTests.OptionsSelection.ShowCheckBoxSelectorInGroupRow = DefaultBoolean.True;
        // The box alone is a small target.
        viewTests.OptionsSelection.UseIndicatorForSelection = false;
        viewTests.GroupFormat = "{1}";
        colTestsPanel.GroupIndex = 0;
        viewTests.SelectionChanged += (_, _) => ShowSelection();
        viewTests.RowClick += (_, e) =>
        {
            if (e.RowHandle >= 0 && e.HitInfo.InRowCell && e.HitInfo.Column?.FieldName == nameof(TestRow.Name))
            {
                viewTests.InvertRowSelection(e.RowHandle);
                DXMouseEventArgs.GetMouseArgs(e).Handled = true;
            }
        };

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    protected override string HeaderHint => "Referans aralıkları hastanın cinsiyetine göre gösterilir";

    protected override string SavedText => "Tetkik istendi";

    protected override bool NamesPatient => true;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var record = await _treatments.GetAsync(_target.TreatmentId, cancellationToken);
        ShowPatient(record);
        gridTests.DataSource = LabTestCatalog.All.Select(t => new TestRow(t, record.Document.Gender)).ToList();
        ShowSelection();
    }

    private List<string> Selected()
        => viewTests.GetSelectedRows().Where(r => r >= 0).Select(viewTests.GetRow).OfType<TestRow>()
            .Select(t => t.Code).ToList();

    private void ShowSelection()
    {
        var count = Selected().Count;
        labelSelection.Text = count == 0 ? "Henüz tetkik seçilmedi" : $"{count} tetkik seçildi";
        btnSave.Enabled = count > 0;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var request = new LabOrderRequest
        {
            TreatmentId = _target.TreatmentId, TestCodes = Selected(), Notes = txtNotes.Text,
        };
        Save(
            errorProvider,
            new Dictionary<string, Control> { [nameof(LabOrderRequest.Notes)] = txtNotes },
            token => _laboratory.OrderAsync(request, token));
    }

    private sealed class TestRow(LabTest test, Gender gender)
    {
        public string Code => test.Code;

        public string Panel => test.Panel;

        public string Name => test.Name;

        public string Unit => test.Unit;

        public string Range => LabRow.RangeText(test.RangeFor(gender).Low, test.RangeFor(gender).High);
    }
}
