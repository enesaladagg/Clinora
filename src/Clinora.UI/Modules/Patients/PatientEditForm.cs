using System.ComponentModel;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Patients;

public partial class PatientEditForm : BaseEditForm
{
    private readonly IPatientService _patients;
    private readonly IMedicationService _medications;
    private readonly EditTarget _target;
    private readonly bool _showMedicalProfile;
    private readonly BindingList<AllergyRow> _allergyRows = [];
    private readonly BindingList<ConditionRow> _conditionRows = [];
    private readonly BindingList<MedicationRow> _medicationRows = [];
    private PatientEditModel _model = new();

    public PatientEditForm(
        IPatientService patients,
        IMedicationService medications,
        IUserSessionContext session,
        ExceptionPresenter presenter,
        EditTarget target)
    {
        _patients = patients;
        _medications = medications;
        _target = target;
        _showMedicalProfile = session.Has(Permission.ViewClinical);
        InitializeComponent();
        MarkRequired(txtFirstName, txtLastName, txtNationalId, dateBirth, lookGender);
        Attach(presenter);

        Captions.Bind(lookGender, Captions.OptionsOf<Gender>());
        Captions.Bind(lookBloodType, Captions.OptionsOf<BloodType>());
        Captions.Bind(repoAllergiesAllergenCode, Captions.Allergens);
        Captions.Bind(repoAllergiesSeverity, Captions.OptionsOf<AllergySeverity>());

        GridHelpers.PromptForNewRows(viewAllergies, viewConditions, viewMedications);
        gridAllergies.DataSource = _allergyRows;
        gridConditions.DataSource = _conditionRows;
        gridMedications.DataSource = _medicationRows;

        btnSave.Click += OnSave;
        btnRemoveAllergies.Click += (_, _) => viewAllergies.DeleteSelectedRows();
        btnRemoveConditions.Click += (_, _) => viewConditions.DeleteSelectedRows();
        btnRemoveMedications.Click += (_, _) => viewMedications.DeleteSelectedRows();

        if (!_showMedicalProfile)
        {
            // Controls inside a layout are hidden through their layout items.
            itemTabControl.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            itemCheckPacemaker.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
        }
    }

    protected override string HeaderHint
        => _showMedicalProfile ? "Kimlik, iletişim ve tıbbi bilgiler" : "Kimlik ve iletişim bilgileri";

    protected override string SavedText => "Hasta kaydedildi";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var catalogue = await _medications.ListAsync(cancellationToken);
        repoMedicationsMedicationId.DataSource = catalogue.ToList();
        repoMedicationsMedicationId.ValueMember = nameof(MedicationDto.Id);
        repoMedicationsMedicationId.DisplayMember = nameof(MedicationDto.TradeName);
        repoMedicationsMedicationIdView.Columns.Clear();
        repoMedicationsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.TradeName), "İlaç");
        repoMedicationsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.ActiveIngredient), "Etken Madde");

        _model = _target.Id is { } id
            ? await _patients.GetAsync(id, cancellationToken)
            : new PatientEditModel { BirthDate = new DateOnly(1990, 1, 1) };
        Show(_model);
        if (_target.Id is null)
        {
            // A suggested birth date or gender would be saved by mistake sooner or later.
            dateBirth.EditValue = null;
            lookGender.EditValue = null;
        }
    }

    private void Show(PatientEditModel model)
    {
        bindingSource.DataSource = model;
        dateBirth.EditValue = model.BirthDate.ToDateTime(TimeOnly.MinValue);
        Text = model.Id is null ? "Yeni Hasta" : $"Hasta Kartı - {model.ProtocolNumber}";

        foreach (var allergy in model.Allergies)
        {
            _allergyRows.Add(new AllergyRow
            {
                AllergenCode = allergy.AllergenCode,
                Severity = allergy.Severity,
                Reaction = allergy.Reaction,
            });
        }

        foreach (var condition in model.ChronicConditions)
        {
            _conditionRows.Add(new ConditionRow
            {
                Icd10Code = condition.Icd10Code,
                Name = condition.Name,
                DiagnosedOn = condition.DiagnosedOn?.ToDateTime(TimeOnly.MinValue),
            });
        }

        foreach (var medication in model.Medications)
        {
            _medicationRows.Add(new MedicationRow
            {
                Id = medication.Id,
                MedicationId = medication.MedicationId,
                FreeTextName = medication.FreeTextName,
                Dosage = medication.Dosage,
                StartDate = medication.StartDate?.ToDateTime(TimeOnly.MinValue),
                EndDate = medication.EndDate?.ToDateTime(TimeOnly.MinValue),
            });
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        viewAllergies.Commit();
        viewConditions.Commit();
        viewMedications.Commit();
        bindingSource.EndEdit();
        Collect();

        errorProvider.ClearErrors();
        var fields = new Dictionary<string, Control>
        {
            [nameof(PatientEditModel.FirstName)] = txtFirstName,
            [nameof(PatientEditModel.LastName)] = txtLastName,
            [nameof(PatientEditModel.NationalId)] = txtNationalId,
            [nameof(PatientEditModel.BirthDate)] = dateBirth,
            [nameof(PatientEditModel.Gender)] = lookGender,
            [nameof(PatientEditModel.Phone)] = txtPhone,
            [nameof(PatientEditModel.Email)] = txtEmail,
            [nameof(PatientEditModel.Address)] = memoAddress,
        };
        Save(errorProvider, fields, cancellationToken => _patients.SaveAsync(_model, cancellationToken));
    }

    private void Collect()
    {
        if (lookGender.EditValue is not Gender)
        {
            // An empty choice leaves the first gender in the model; a value outside the list fails the check instead.
            _model.Gender = (Gender)(-1);
        }

        _model.BirthDate = dateBirth.EditValue is DateTime birth ? DateOnly.FromDateTime(birth) : default;

        _model.Allergies = _allergyRows.Select(row => new AllergyModel
        {
            AllergenCode = row.AllergenCode ?? string.Empty,
            AllergenName = Captions.Allergens.FirstOrDefault(a => Equals(a.Value, row.AllergenCode))?.Text
                ?? row.AllergenCode ?? string.Empty,
            Severity = row.Severity,
            Reaction = row.Reaction,
        }).ToList();

        _model.ChronicConditions = _conditionRows.Select(row => new ChronicConditionModel
        {
            Icd10Code = (row.Icd10Code ?? string.Empty).Trim().ToUpperInvariant(),
            Name = row.Name ?? string.Empty,
            DiagnosedOn = ToDate(row.DiagnosedOn),
        }).ToList();

        _model.Medications = _medicationRows.Select(row => new CurrentMedicationModel
        {
            Id = row.Id,
            MedicationId = row.MedicationId,
            FreeTextName = row.FreeTextName,
            Dosage = row.Dosage,
            StartDate = ToDate(row.StartDate),
            EndDate = ToDate(row.EndDate),
        }).ToList();
    }

    private static DateOnly? ToDate(DateTime? value) => value is { } date ? DateOnly.FromDateTime(date) : null;
}
