using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

public partial class StaffListControl : BaseModuleControl
{
    private readonly IStaffService _staff;
    private readonly IDialogFactory _dialogs;

    public StaffListControl(IStaffService staff, IDialogFactory dialogs, ExceptionPresenter presenter)
    {
        _staff = staff;
        _dialogs = dialogs;
        InitializeComponent();
        GridHelpers.ShowEmptyText(gridView);
        Attach(presenter);

        btnNew.Click += (_, _) => Edit(null);
        btnEdit.Click += (_, _) => EditFocused();
        btnDelete.Click += OnDelete;
        btnAccount.Click += OnAccount;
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

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
        => gridControl.DataSource = (await _staff.ListAsync(cancellationToken)).ToList();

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
            && GridHelpers.Confirm(this, $"{member.FullName} ve giriş hesabı silinsin mi?"))
        {
            Execute(async cancellationToken =>
            {
                await _staff.DeleteAsync(member.Id, cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }
}
