using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Asks for an examination and warns while it is being chosen, not only when it is saved.</summary>
public partial class ImagingOrderForm : BaseEditForm
{
    private const int PregnancyRow = 3;
    private const int WarningRow = 4;
    private const int ReasonRow = 5;

    private readonly IImagingService _imaging;
    private readonly ITreatmentService _treatments;
    private readonly TreatmentTarget _target;
    private readonly Dictionary<int, double> _rowHeights = [];
    private TreatmentDetail? _record;

    public ImagingOrderForm(
        IImagingService imaging, ITreatmentService treatments, ExceptionPresenter presenter, TreatmentTarget target)
    {
        _imaging = imaging;
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        MarkRequired(lookModality, comboBodyPart, memoQuestion, radioPregnancy, txtRiskReason);
        Attach(presenter);

        Captions.Bind(lookModality, Captions.OptionsOf<ImagingModality>());
        Captions.Bind(lookSide, Captions.OptionsOf<ImagingSide>());
        lookSide.EditValue = ImagingSide.None;
        radioPregnancy.Properties.Items.AddRange(new RadioGroupItem[] { new(false, "Yok"), new(true, "Var veya bilinmiyor") });
        lookModality.EditValueChanged += (_, _) =>
        {
            SuggestBodyParts();
            ShowSafety();
        };
        radioPregnancy.SelectedIndexChanged += (_, _) => ShowSafety();

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    protected override string HeaderHint => "Yöntemi, bölgeyi ve çekimin yanıtlaması gereken soruyu yazın";

    protected override string SavedText => "Görüntüleme istendi";

    protected override bool NamesPatient => true;

    private ImagingModality? Modality => lookModality.EditValue as ImagingModality?;

    private bool AsksForPregnancy => _record is { Document: var patient } && Modality is { } modality
        && ImagingSafety.AsksForPregnancy(modality, patient.Gender, patient.BirthDate, ClinicTime.Today(TimeProvider.System));

    private bool? MayBePregnant => AsksForPregnancy ? radioPregnancy.EditValue as bool? : null;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var rows = layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions;
        foreach (var row in new[] { PregnancyRow, WarningRow, ReasonRow })
        {
            _rowHeights[row] = rows[row].Height;
        }

        _record = await _treatments.GetAsync(_target.TreatmentId, cancellationToken);
        ShowPatient(_record);
        lookModality.EditValue = ImagingModality.XRay;
        lookModality.Select();
    }

    private void SuggestBodyParts()
    {
        comboBodyPart.Properties.Items.Clear();
        if (Modality is { } modality)
        {
            comboBodyPart.Properties.Items.AddRange(ImagingBodyParts.For(modality).ToArray());
        }
    }

    /// <summary>Questions and warnings that do not concern this patient take no room.</summary>
    private void ShowSafety()
    {
        IReadOnlyList<string> warnings = _record is { } record && Modality is { } modality
            ? ImagingSafety.WarningsFor(modality, record.Profile.HasPacemaker, MayBePregnant == true)
            : [];
        PatientStrip.Paint(labelWarning, Tone.Danger, "warning");
        labelWarning.Text = string.Join(Environment.NewLine, warnings);
        layoutMain.BeginUpdate();
        ShowRow(itemRadioPregnancy, PregnancyRow, AsksForPregnancy);
        ShowRow(itemLabelWarning, WarningRow, warnings.Count > 0);
        ShowRow(itemTxtRiskReason, ReasonRow, warnings.Count > 0);
        layoutMain.EndUpdate();
    }

    private void ShowRow(DevExpress.XtraLayout.LayoutControlItem item, int row, bool visible)
    {
        item.Visibility = visible ? LayoutVisibility.Always : LayoutVisibility.Never;
        layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions[row].Height = visible ? _rowHeights[row] : 1;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        // The warning is already on the screen; the general message of the rule would only repeat it.
        if (txtRiskReason.Visible && string.IsNullOrWhiteSpace(txtRiskReason.Text))
        {
            errorProvider.SetError(txtRiskReason, "Gerekçe yazın.");
            ShowBanner("Uyarıya rağmen istenecekse gerekçesini yazın.");
            txtRiskReason.Select();
            return;
        }

        var request = new ImagingOrderRequest
        {
            TreatmentId = _target.TreatmentId,
            Modality = Modality ?? (ImagingModality)(-1),
            BodyPart = comboBodyPart.Text,
            Side = lookSide.EditValue as ImagingSide? ?? ImagingSide.None,
            Question = memoQuestion.Text,
            MayBePregnant = MayBePregnant,
            RiskReason = txtRiskReason.Text,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(ImagingOrderRequest.Modality)] = lookModality,
            [nameof(ImagingOrderRequest.BodyPart)] = comboBodyPart,
            [nameof(ImagingOrderRequest.Question)] = memoQuestion,
            [nameof(ImagingOrderRequest.RiskReason)] = txtRiskReason,
        };
        Save(errorProvider, fields, token => _imaging.OrderAsync(request, token));
    }
}
