using System.ComponentModel;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class DoctorEditForm : BaseEditForm
{
    private readonly IDoctorService _doctors;
    private readonly IDepartmentService _departments;
    private readonly EditTarget _target;
    private readonly BindingList<WorkingHourRow> _hourRows = [];
    private DoctorEditModel _model = new();

    public DoctorEditForm(
        IDoctorService doctors, IDepartmentService departments, ExceptionPresenter presenter, EditTarget target)
    {
        _doctors = doctors;
        _departments = departments;
        _target = target;
        InitializeComponent();
        MarkRequired(txtFirstName, txtLastName, txtNationalId, dateBirth, lookGender, lookDepartment, txtTitle, txtDiploma);
        Attach(presenter);

        Captions.Bind(lookGender, Captions.OptionsOf<Gender>());
        Captions.Bind(repoHoursDay, Captions.OptionsOf<DayOfWeek>());
        GridHelpers.PromptForNewRows(viewHours);
        GridHelpers.TranslateCells(viewHours);
        gridHours.DataSource = _hourRows;
        btnSave.Click += OnSave;
        btnRemoveHours.Click += (_, _) => viewHours.DeleteSelectedRows();
    }

    protected override string HeaderHint => "Kimlik, bölüm ve haftalık çalışma saatleri";

    protected override string SavedText => "Hekim kaydedildi";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var departments = await _departments.ListAsync(cancellationToken);
        Captions.Bind(lookDepartment, departments.Select(d => new Option(d.Id, d.Name)).ToList());

        _model = _target.Id is { } id
            ? await _doctors.GetAsync(id, cancellationToken)
            : new DoctorEditModel { BirthDate = new DateOnly(1985, 1, 1), WorkingHours = StandardWeek() };

        bindingSource.DataSource = _model;
        dateBirth.EditValue = _model.BirthDate.ToDateTime(TimeOnly.MinValue);
        Text = _model.Id is null ? "Yeni Hekim" : "Hekim Kartı";
        if (_model.Id is null)
        {
            // A suggested birth date or gender would be saved by mistake sooner or later.
            dateBirth.EditValue = null;
            lookGender.EditValue = null;
        }

        foreach (var hour in _model.WorkingHours)
        {
            _hourRows.Add(new WorkingHourRow
            {
                Day = hour.DayOfWeek,
                Start = hour.StartTime.ToTimeSpan(),
                End = hour.EndTime.ToTimeSpan(),
            });
        }
    }

    /// <summary>
    /// Monday to Friday, proposed for a new doctor: without working hours no appointment can be booked.
    /// </summary>
    private static List<WorkingHourModel> StandardWeek()
        => Enumerable.Range((int)DayOfWeek.Monday, 5)
            .SelectMany(day => new[]
            {
                new WorkingHourModel { DayOfWeek = (DayOfWeek)day, StartTime = new(9, 0), EndTime = new(12, 0) },
                new WorkingHourModel { DayOfWeek = (DayOfWeek)day, StartTime = new(13, 0), EndTime = new(17, 0) },
            })
            .ToList();

    private void OnSave(object? sender, EventArgs e)
    {
        viewHours.Commit();
        bindingSource.EndEdit();
        if (lookGender.EditValue is not Gender)
        {
            _model.Gender = (Gender)(-1);
        }

        _model.BirthDate = dateBirth.EditValue is DateTime birth ? DateOnly.FromDateTime(birth) : default;
        _model.WorkingHours = _hourRows.Select(row => new WorkingHourModel
        {
            DayOfWeek = row.Day,
            StartTime = TimeOnly.FromTimeSpan(row.Start),
            EndTime = TimeOnly.FromTimeSpan(row.End),
        }).ToList();

        var fields = new Dictionary<string, Control>
        {
            [nameof(DoctorEditModel.FirstName)] = txtFirstName,
            [nameof(DoctorEditModel.LastName)] = txtLastName,
            [nameof(DoctorEditModel.NationalId)] = txtNationalId,
            [nameof(DoctorEditModel.BirthDate)] = dateBirth,
            [nameof(DoctorEditModel.Gender)] = lookGender,
            [nameof(DoctorEditModel.Phone)] = txtPhone,
            [nameof(DoctorEditModel.Email)] = txtEmail,
            [nameof(DoctorEditModel.DepartmentId)] = lookDepartment,
            [nameof(DoctorEditModel.Title)] = txtTitle,
            [nameof(DoctorEditModel.DiplomaNumber)] = txtDiploma,
        };
        Save(errorProvider, fields, cancellationToken => _doctors.SaveAsync(_model, cancellationToken));
    }

    private sealed class WorkingHourRow
    {
        public DayOfWeek Day { get; set; } = DayOfWeek.Monday;

        public TimeSpan Start { get; set; } = TimeSpan.FromHours(9);

        public TimeSpan End { get; set; } = TimeSpan.FromHours(12);
    }
}
