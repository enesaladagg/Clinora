using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;

namespace Clinora.UI.Shell;

/// <summary>Lets the signed-in user replace their own password.</summary>
public partial class ChangePasswordForm : BaseEditForm
{
    private readonly IAuthenticationService _authentication;

    public ChangePasswordForm(IAuthenticationService authentication, ExceptionPresenter presenter)
    {
        _authentication = authentication;
        InitializeComponent();
        Attach(presenter);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        btnSave.Click += (_, _) => Submit();
        btnCancel.Click += (_, _) => Close();
    }

    private void Submit()
        => Save(errorProvider, new Dictionary<string, Control>(), cancellationToken =>
            txtPassword.Text == txtRepeat.Text
                ? _authentication.ChangePasswordAsync(txtCurrent.Text, txtPassword.Text, cancellationToken)
                : throw new DomainException("Yeni parolalar birbiriyle aynı değil."));
}
