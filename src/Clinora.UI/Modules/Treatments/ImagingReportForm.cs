using System.ComponentModel;
using System.IO;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Treatments;

/// <summary>The report and the pictures of one examination: written by the doctor of the visit, read by the others.</summary>
public partial class ImagingReportForm : BaseEditForm
{
    private const int PreviewSide = 1400;

    private readonly IImagingService _imaging;
    private readonly ITreatmentService _treatments;
    private readonly IDialogFactory _dialogs;
    private readonly ImagingTarget _target;
    private readonly BindingList<Picture> _pictures = [];
    private readonly List<Guid> _removed = [];
    private bool _canEdit;
    private uint _version;

    public ImagingReportForm(
        IImagingService imaging,
        ITreatmentService treatments,
        IDialogFactory dialogs,
        ExceptionPresenter presenter,
        ImagingTarget target)
    {
        _imaging = imaging;
        _treatments = treatments;
        _dialogs = dialogs;
        _target = target;
        InitializeComponent();
        MarkRequired(datePerformed, txtReportedBy, memoFindings, memoConclusion);
        Attach(presenter);

        datePerformed.Properties.MaxValue = DateTime.Today;
        listImages.DataSource = _pictures;
        listImages.DisplayMember = nameof(Picture.FileName);
        listImages.SelectedIndexChanged += (_, _) => ShowPicture();
        btnImageAdd.Click += (_, _) => ChoosePictures();
        btnImageRemove.Click += (_, _) => RemovePicture();
        btnImageOpen.Click += (_, _) => Enlarge();
        pictureImage.DoubleClick += (_, _) => Enlarge();
        FormClosed += (_, _) => Show(null);

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    protected override string HeaderHint => "Raporu ve çekim görüntülerini ekleyin";

    protected override string SavedText => "Görüntüleme raporu kaydedildi";

    protected override bool NamesPatient => true;

    private Picture? Chosen => listImages.SelectedItem as Picture;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var detail = await _imaging.GetAsync(_target.OrderId, cancellationToken);
        ShowPatient(await _treatments.GetAsync(detail.Order.TreatmentId, cancellationToken));
        SetHint($"{ImagingRow.TitleOf(detail.Order)}, istem: {ClinicTime.ToLocal(detail.Order.OrderedAt):dd.MM.yyyy HH:mm}");
        PatientStrip.Paint(labelQuestion, detail.RiskReason is null ? Tone.Info : Tone.Warning, "info");
        labelQuestion.Text = $"<b>Klinik soru:</b> {PatientStrip.Plain(detail.Order.Question)}"
            + (detail.RiskReason is null ? string.Empty : $"      <b>Risk gerekçesi:</b> {PatientStrip.Plain(detail.RiskReason)}");
        labelQuestion.ToolTip = detail.Order.Question;

        _version = detail.Version;
        datePerformed.EditValue = (detail.PerformedOn ?? ClinicTime.Today(TimeProvider.System)).ToDateTime(TimeOnly.MinValue);
        txtFacility.Text = detail.Facility;
        txtReportedBy.Text = detail.ReportedBy;
        txtTechnique.Text = detail.Technique;
        memoFindings.Text = detail.Findings;
        memoConclusion.Text = detail.Order.Conclusion;
        foreach (var image in detail.Images)
        {
            _pictures.Add(new Picture(image.Id, image.FileName, image.Content));
        }

        _canEdit = detail.Order.CanReport;
        if (!_canEdit)
        {
            layoutMain.OptionsView.IsReadOnly = DefaultBoolean.True;
            itemBtnSave.Visibility = LayoutVisibility.Never;
            itemBtnImageAdd.Visibility = itemBtnImageRemove.Visibility = LayoutVisibility.Never;
            btnCancel.Text = "Kapat";
            itemBtnCancel.OptionsTableLayoutItem.ColumnIndex = itemBtnSave.OptionsTableLayoutItem.ColumnIndex;
        }

        ShowPicture();
        txtReportedBy.Select();
    }

    private void ShowPicture()
    {
        var chosen = Chosen;
        Show(chosen is null ? null : ImagingPictures.Decode(chosen.Content, PreviewSide));
        btnImageAdd.Enabled = _canEdit && _pictures.Count < ImagingOrder.MaxImages;
        btnImageRemove.Enabled = _canEdit && chosen is not null;
        btnImageOpen.Enabled = pictureImage.Image is not null;
    }

    private void Show(Image? image)
    {
        var before = pictureImage.Image;
        pictureImage.Image = image;
        before?.Dispose();
    }

    private void ChoosePictures()
    {
        using var dialog = new XtraOpenFileDialog
        {
            Title = "Çekim görüntüsü seçin",
            Filter = "Görüntü (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
            Multiselect = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            AddPictures(dialog.FileNames);
        }
    }

    /// <summary>Good files are added; the band names the others and says why.</summary>
    internal void AddPictures(IEnumerable<string> paths)
    {
        var problems = new List<string>();
        foreach (var path in paths)
        {
            var name = Path.GetFileName(path);
            if (_pictures.Count >= ImagingOrder.MaxImages)
            {
                problems.Add($"Bir çekime en fazla {ImagingOrder.MaxImages} görüntü eklenebilir; {name} eklenmedi.");
                continue;
            }

            try
            {
                if (new FileInfo(path).Length > ImagingImage.MaxBytes)
                {
                    problems.Add($"{name} çok büyük; bir görüntü en fazla {ImagingImage.MaxBytes / 1024 / 1024} MB olabilir.");
                    continue;
                }

                var content = File.ReadAllBytes(path);
                using var picture = ImagingImage.IsPicture(content) ? ImagingPictures.Decode(content, 64) : null;
                if (picture is null)
                {
                    problems.Add($"{name} açılamıyor; dosya bozuk veya JPG/PNG değil.");
                    continue;
                }

                _pictures.Add(new Picture(null, name, content));
                listImages.SelectedIndex = _pictures.Count - 1;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                problems.Add($"{name} okunamadı.");
            }
        }

        ShowBanner(string.Join(Environment.NewLine, problems));
        ShowPicture();
    }

    /// <summary>A stored picture leaves the database only when the report is saved.</summary>
    private void RemovePicture()
    {
        if (Chosen is not { } chosen)
        {
            return;
        }

        if (chosen.Id is { } id)
        {
            _removed.Add(id);
        }

        _pictures.Remove(chosen);
        ShowPicture();
    }

    private void Enlarge()
    {
        if (Chosen is { } chosen && btnImageOpen.Enabled)
        {
            using var viewer = _dialogs.Create<ImagingViewerForm>(new PictureTarget(chosen.FileName, chosen.Content));
            viewer.ShowDialog(this);
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var model = new ImagingReportModel
        {
            OrderId = _target.OrderId,
            PerformedOn = datePerformed.EditValue is DateTime date ? DateOnly.FromDateTime(date) : null,
            Facility = txtFacility.Text,
            ReportedBy = txtReportedBy.Text,
            Technique = txtTechnique.Text,
            Findings = memoFindings.Text,
            Conclusion = memoConclusion.Text,
            NewImages = _pictures.Where(p => p.Id is null).Select(p => new NewImage(p.FileName, p.Content)).ToList(),
            RemovedImages = _removed,
            Version = _version,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(ImagingReportModel.PerformedOn)] = datePerformed,
            [nameof(ImagingReportModel.Facility)] = txtFacility,
            [nameof(ImagingReportModel.ReportedBy)] = txtReportedBy,
            [nameof(ImagingReportModel.Technique)] = txtTechnique,
            [nameof(ImagingReportModel.Findings)] = memoFindings,
            [nameof(ImagingReportModel.Conclusion)] = memoConclusion,
        };
        Save(errorProvider, fields, token => _imaging.ReportAsync(model, token));
    }

    /// <summary>The id is missing until the picture has been saved.</summary>
    private sealed record Picture(Guid? Id, string FileName, byte[] Content);
}
