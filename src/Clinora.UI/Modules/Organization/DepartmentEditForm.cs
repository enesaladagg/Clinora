using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class DepartmentEditForm : BaseEditForm
{
    private readonly IDepartmentService _departments;
    private readonly DepartmentEditModel _model;

    public DepartmentEditForm(IDepartmentService departments, ExceptionPresenter presenter, DepartmentEditModel model)
    {
        _departments = departments;
        _model = model;
        InitializeComponent();
        Attach(presenter);

        bindingSource.DataSource = model;
        colorPick.EditValue = Color.FromArgb(model.ColorArgb);
        Text = model.Id is null ? "Yeni Bölüm" : "Bölüm";
        btnSave.Click += OnSave;
    }

    protected override string HeaderHint => "Randevu süresi ve takvimde görünen renk";

    protected override string SavedText => "Bölüm kaydedildi";

    private void OnSave(object? sender, EventArgs e)
    {
        bindingSource.EndEdit();
        if (colorPick.EditValue is Color color)
        {
            _model.ColorArgb = color.ToArgb();
        }

        var fields = new Dictionary<string, Control>
        {
            [nameof(DepartmentEditModel.Code)] = txtCode,
            [nameof(DepartmentEditModel.Name)] = txtName,
            [nameof(DepartmentEditModel.DefaultAppointmentMinutes)] = spinMinutes,
        };
        Save(errorProvider, fields, cancellationToken => _departments.SaveAsync(_model, cancellationToken));
    }
}
