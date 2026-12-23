using System.ComponentModel;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Enters the values of one laboratory report; each is judged against its limits while typing.</summary>
public partial class LabResultForm : BaseEditForm
{
    private readonly ILabService _laboratory;
    private readonly ITreatmentService _treatments;
    private readonly LabOrderTarget _target;
    private readonly BindingList<LabRow> _rows = [];
    private uint _version;

    public LabResultForm(
        ILabService laboratory, ITreatmentService treatments, ExceptionPresenter presenter, LabOrderTarget target)
    {
        _laboratory = laboratory;
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        GridHelpers.TranslateCells(viewResults);
        LabGrid.Emphasize(viewResults, colResultsValue);
        // Shown at once, not only after leaving the cell.
        repoValue.EditValueChanged += (_, _) => BeginInvoke(() =>
        {
            viewResults.PostEditor();
            viewResults.RefreshRow(viewResults.FocusedRowHandle);
        });
        gridResults.DataSource = _rows;

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    protected override string HeaderHint => "Laboratuvardan gelen değerleri girin; gelmeyenleri boş bırakın";

    protected override string SavedText => "Tetkik sonuçları kaydedildi";

    protected override bool NamesPatient => true;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var order = await _laboratory.GetOrderAsync(_target.OrderId, cancellationToken);
        ShowPatient(await _treatments.GetAsync(order.TreatmentId, cancellationToken));
        SetHint($"İstem: {ClinicTime.ToLocal(order.OrderedAt):dd.MM.yyyy HH:mm}"
            + (order.Notes is null ? "; gelmeyen sonuçları boş bırakın" : $"; {order.Notes}"));
        _version = order.Version;
        foreach (var line in order.Results)
        {
            _rows.Add(new LabRow(line));
        }

        viewResults.FocusedColumn = colResultsValue;
        gridResults.Select();
    }

    private void OnSave(object? sender, EventArgs e)
    {
        viewResults.Commit();
        var model = new LabResultsModel
        {
            OrderId = _target.OrderId, Values = _rows.ToDictionary(r => r.TestCode, r => r.Value), Version = _version,
        };
        Save(errorProvider, new Dictionary<string, Control>(), token => _laboratory.EnterResultsAsync(model, token));
    }
}
