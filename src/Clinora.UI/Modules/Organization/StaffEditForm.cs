using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class StaffEditForm : BaseEditForm
{
    private readonly IStaffService _staff;
    private readonly EditTarget _target;
    private StaffEditModel _model = new();

    public StaffEditForm(IStaffService staff, ExceptionPresenter presenter, EditTarget target)
    {
        _staff = staff;
        _target = target;
        InitializeComponent();
        MarkRequired(txtFirstName, txtLastName, txtNationalId, dateBirth, lookGender, lookPosition, dateHire);
        Attach(presenter);

        Captions.Bind(lookGender, Captions.OptionsOf<Gender>());
        Captions.Bind(lookPosition, Captions.OptionsOf<StaffPosition>());
        btnSave.Click += OnSave;
    }

    protected override string HeaderHint => "Kimlik, iletişim ve görev bilgileri";

    protected override string SavedText => "Personel kaydedildi";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        _model = _target.Id is { } id
            ? await _staff.GetAsync(id, cancellationToken)
            : new StaffEditModel
            {
                BirthDate = new DateOnly(1990, 1, 1),
                HireDate = DateOnly.FromDateTime(DateTime.Today),
            };

        bindingSource.DataSource = _model;
        dateBirth.EditValue = _model.BirthDate.ToDateTime(TimeOnly.MinValue);
        dateHire.EditValue = _model.HireDate.ToDateTime(TimeOnly.MinValue);
        Text = _model.Id is null ? "Yeni Personel" : "Personel Kartı";
        if (_model.Id is null)
        {
            // A suggested birth date or gender would be saved by mistake sooner or later.
            dateBirth.EditValue = null;
            lookGender.EditValue = null;
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        bindingSource.EndEdit();
        if (lookGender.EditValue is not Gender)
        {
            _model.Gender = (Gender)(-1);
        }

        _model.BirthDate = dateBirth.EditValue is DateTime birth ? DateOnly.FromDateTime(birth) : default;
        _model.HireDate = dateHire.EditValue is DateTime hire ? DateOnly.FromDateTime(hire) : default;

        var fields = new Dictionary<string, Control>
        {
            [nameof(StaffEditModel.FirstName)] = txtFirstName,
            [nameof(StaffEditModel.LastName)] = txtLastName,
            [nameof(StaffEditModel.NationalId)] = txtNationalId,
            [nameof(StaffEditModel.BirthDate)] = dateBirth,
            [nameof(StaffEditModel.Gender)] = lookGender,
            [nameof(StaffEditModel.Phone)] = txtPhone,
            [nameof(StaffEditModel.Email)] = txtEmail,
            [nameof(StaffEditModel.HireDate)] = dateHire,
        };
        Save(errorProvider, fields, cancellationToken => _staff.SaveAsync(_model, cancellationToken));
    }
}
