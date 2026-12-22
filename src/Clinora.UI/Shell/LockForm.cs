using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Shell;

/// <summary>Covers an unattended session. Open work stays as it is until the same user returns.</summary>
public partial class LockForm : BaseEditForm
{
    private readonly IAuthenticationService _authentication;

    public LockForm(IAuthenticationService authentication, IUserSessionContext session, ExceptionPresenter presenter)
    {
        _authentication = authentication;
        InitializeComponent();
        Attach(presenter);
        txtUser.Text = session.Current?.DisplayName;
        btnSave.Click += OnUnlock;
        // Closing the window any other way must not unlock, so every other way out is signing out.
        btnCancel.Click += (_, _) =>
        {
            if (GridHelpers.Confirm(this, "Oturum kapatılsın mı? Kaydedilmemiş çalışma varsa kaybolur."))
            {
                DialogResult = DialogResult.Abort;
            }
        };
        AcceptButton = btnSave;
    }

    protected override string HeaderHint => "Bir süre işlem yapılmadı. Devam etmek için parolanızı girin.";

    protected override string SavedText => "Oturum açıldı, kaldığınız yerden devam edebilirsiniz";

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        txtPassword.Select();
    }

    private void OnUnlock(object? sender, EventArgs e)
    {
        var password = txtPassword.Text;
        txtPassword.Text = string.Empty;
        Save(errorProvider, new Dictionary<string, Control>(),
            cancellationToken => _authentication.ConfirmPasswordAsync(password, cancellationToken));
        txtPassword.Select();
    }
}
