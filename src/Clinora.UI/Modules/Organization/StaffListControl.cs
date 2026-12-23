using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class StaffListControl : BaseModuleControl
{
    private readonly IStaffService _staff;
    private readonly IUserAccountService _accounts;
    private readonly IDialogFactory _dialogs;

    public StaffListControl(
        IStaffService staff, IUserAccountService accounts, IDialogFactory dialogs, ExceptionPresenter presenter)
    {
        _staff = staff;
        _accounts = accounts;
        _dialogs = dialogs;
        InitializeComponent();
        GridHelpers.ShowEmptyText(gridView);
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "Personel");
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

    private void OnAccount(object? sender, EventArgs e)
    {
        if (gridView.Focused<StaffDto>() is not { } member)
        {
            return;
        }

        using var form = _dialogs.Create<AccountForm>(
            new AccountDraft(new AccountOwner(null, member.Id), member.FullName));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void OnRevoke(object? sender, EventArgs e)
    {
        if (gridView.Focused<StaffDto>() is { HasAccount: true } member
            && GridHelpers.Confirm(this, $"{member.FullName} için giriş hesabı kapatılsın mı? Kişinin kaydı kalır, yalnızca giriş yapamaz."))
        {
            Execute(async cancellationToken =>
            {
                await _accounts.RevokeAsync(new AccountOwner(null, member.Id), cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        gridControl.DataSource = (await _staff.ListAsync(cancellationToken)).ToList();
        UpdateRevoke();
    }

    private void UpdateRevoke() => btnRevoke.Enabled = gridView.Focused<StaffDto>()?.HasAccount == true;

    private void EditFocused()
    {
        if (gridView.Focused<StaffDto>() is { } member)
        {
            Edit(member.Id);
        }
    }

    private void Edit(Guid? id)
    {
        using var form = _dialogs.Create<StaffEditForm>(new EditTarget(id));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void OnDelete(object? sender, EventArgs e)
    {
        if (gridView.Focused<StaffDto>() is { } member
            && GridHelpers.Confirm(this, $"{member.FullName} silinsin mi?" + (member.HasAccount ? " Giriş hesabı da silinir." : string.Empty)))
        {
            Execute(async cancellationToken =>
            {
                await _staff.DeleteAsync(member.Id, cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }
}
