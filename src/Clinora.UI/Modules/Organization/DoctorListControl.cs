using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class DoctorListControl : BaseModuleControl
{
    private readonly IDoctorService _doctors;
    private readonly IDialogFactory _dialogs;

    public DoctorListControl(IDoctorService doctors, IDialogFactory dialogs, ExceptionPresenter presenter)
    {
        _doctors = doctors;
        _dialogs = dialogs;
        InitializeComponent();
        GridHelpers.ShowEmptyText(gridView);
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "Hekimler");
        GridHelpers.ShowAsPill(colgridViewHasAccount, "Var", "Yok");

        btnNew.Click += (_, _) => Edit(null);
        btnEdit.Click += (_, _) => EditFocused();
        btnDelete.Click += OnDelete;
        btnAccount.Click += OnAccount;
        btnRevoke.Click += OnRevoke;
        // Without an account there is nothing to close.
        gridView.FocusedRowObjectChanged += (_, _) => UpdateRevoke();
        UpdateRevoke();
        btnRefresh.Click += (_, _) => Reload();
        gridView.DoubleClick += (_, _) => EditFocused();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        gridControl.DataSource = (await _doctors.ListAsync(cancellationToken)).ToList();
        UpdateRevoke();
    }

    private void UpdateRevoke() => btnRevoke.Enabled = gridView.Focused<DoctorDto>()?.HasAccount == true;

    private void EditFocused()
    {
        if (gridView.Focused<DoctorDto>() is { } doctor)
        {
            Edit(doctor.Id);
        }
    }

    private void Edit(Guid? id)
    {
        using var form = _dialogs.Create<DoctorEditForm>(new EditTarget(id));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void OnDelete(object? sender, EventArgs e)
    {
        if (gridView.Focused<DoctorDto>() is { } doctor
            && GridHelpers.Confirm(this, $"{doctor.DisplayName} silinsin mi? Çalışma saatleri" + (doctor.HasAccount ? " ve giriş hesabı" : string.Empty) + " da silinir."))
        {
            Apply(token => _doctors.DeleteAsync(doctor.Id, token));
        }
    }

    private void OnAccount(object? sender, EventArgs e)
    {
        if (gridView.Focused<DoctorDto>() is not { } doctor)
        {
            return;
        }

        using var form = _dialogs.Create<AccountForm>(
            new AccountDraft(new AccountOwner(doctor.Id, null), doctor.FullName));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void OnRevoke(object? sender, EventArgs e)
    {
        if (gridView.Focused<DoctorDto>() is { HasAccount: true } doctor
            && GridHelpers.Confirm(this, $"{doctor.DisplayName} için giriş hesabı kapatılsın mı? Kişinin kaydı kalır, yalnızca giriş yapamaz."))
        {
            Apply(token => _doctors.RevokeAccountAsync(doctor.Id, token));
        }
    }

    private void Apply(Func<CancellationToken, Task> change)
        => Execute(async cancellationToken =>
        {
            await change(cancellationToken);
            await LoadDataAsync(cancellationToken);
        });
}
