using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Organization;

/// <summary>Who the account belongs to, with a proposed username for a new one.</summary>
public sealed record AccountDraft(AccountOwner Owner, string PersonName);

/// <summary>Opens a login account or resets its password.</summary>
public partial class AccountForm : BaseEditForm
{
    private readonly IUserAccountService _accounts;
    private readonly AccountDraft _draft;

    public AccountForm(IUserAccountService accounts, ExceptionPresenter presenter, AccountDraft draft)
    {
        _accounts = accounts;
        _draft = draft;
        InitializeComponent();
        MarkRequired(txtUsername, lookRole);
        Attach(presenter);

        var isDoctor = draft.Owner.DoctorId is not null;
        Captions.Bind(lookRole, isDoctor
            ? [new Option(UserRole.Doctor, Captions.Of(UserRole.Doctor))]
            : [new Option(UserRole.Receptionist, Captions.Of(UserRole.Receptionist)), new Option(UserRole.Admin, Captions.Of(UserRole.Admin))]);
        lookRole.EditValue = isDoctor ? UserRole.Doctor : UserRole.Receptionist;
        lookRole.Enabled = !isDoctor;
        itemLabelState.Visibility = LayoutVisibility.Always;

        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        AcceptButton = btnSave;
    }

    protected override string HeaderHint => "Kullanıcı adı, rol ve parola";

    protected override string SavedText => "Giriş hesabı kaydedildi";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var account = await _accounts.GetAsync(_draft.Owner, cancellationToken);
        Text = $"Giriş Hesabı - {_draft.PersonName}";
        if (account is null)
        {
            txtUsername.Text = Suggest(_draft.PersonName, _draft.Owner.DoctorId is not null);
            labelState.Text = "Yeni hesap açılacak.";
            MarkRequired(txtPassword, txtRepeat);
        }
        else
        {
            txtUsername.Text = account.Username;
            lookRole.EditValue = account.Role;
            labelState.Text = "Hesap var. Parola aynı kalacaksa iki parola kutusunu da boş bırakın.";
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        errorProvider.ClearErrors();
        if (txtPassword.Text != txtRepeat.Text)
        {
            errorProvider.SetError(txtRepeat, "Parolalar aynı değil.");
            return;
        }

        var model = new AccountEditModel
        {
            DoctorId = _draft.Owner.DoctorId,
            StaffId = _draft.Owner.StaffId,
            Username = txtUsername.Text,
            Password = txtPassword.Text,
            Role = lookRole.EditValue is UserRole role ? role : UserRole.Receptionist,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(AccountEditModel.Username)] = txtUsername,
            [nameof(AccountEditModel.Password)] = txtPassword,
            [nameof(AccountEditModel.Role)] = lookRole,
        };
        Save(errorProvider, fields, cancellationToken => _accounts.SaveAsync(model, cancellationToken));
    }

    /// <summary>"Işıl Irmak" becomes "dr.irmak" for a doctor, "isil.irmak" otherwise.</summary>
    private static string Suggest(string personName, bool isDoctor)
    {
        var parts = personName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return string.Empty;
        }

        var last = Ascii(parts[^1]);
        return isDoctor ? $"dr.{last}" : parts.Length > 1 ? $"{Ascii(parts[0])}.{last}" : last;

        static string Ascii(string word) => new(word
            .Select(c => c switch
            {
                'ç' or 'Ç' => 'c',
                'ğ' or 'Ğ' => 'g',
                'ı' or 'İ' or 'I' => 'i',
                'ö' or 'Ö' => 'o',
                'ş' or 'Ş' => 's',
                'ü' or 'Ü' => 'u',
                _ => char.ToLowerInvariant(c),
            })
            .Where(char.IsAsciiLetterOrDigit)
            .ToArray());
    }
}
