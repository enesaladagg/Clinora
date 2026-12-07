using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;

namespace Clinora.UI.Shell;

public partial class LoginForm : BaseEditForm
{
    private readonly IAuthenticationService _authentication;
    private readonly ExceptionPresenter _presenter;

    public LoginForm(IAuthenticationService authentication, ExceptionPresenter presenter)
    {
        _authentication = authentication;
        _presenter = presenter;
        InitializeComponent();
        Attach(presenter);
        btnSignIn.Click += OnSignIn;
        labelTitle.ImageOptions.Image = Branding.CreateMark(LogicalToDeviceUnits(40));
        labelTitle.ImageOptions.Alignment = ContentAlignment.MiddleLeft;
        labelTitle.ImageAlignToText = DevExpress.XtraEditors.ImageAlignToText.LeftCenter;
        labelTitle.IndentBetweenImageAndText = LogicalToDeviceUnits(12);
        labelTitle.Text = "Clinora";
    }

    private void OnSignIn(object? sender, EventArgs e)
    {
        labelError.Text = " ";
        errorProvider.ClearErrors();
        if (string.IsNullOrWhiteSpace(txtUsername.Text))
        {
            errorProvider.SetError(txtUsername, "Kullanıcı adını yazın.");
            return;
        }

        if (string.IsNullOrEmpty(txtPassword.Text))
        {
            errorProvider.SetError(txtPassword, "Parolayı yazın.");
            return;
        }

        _ = SignInAsync();
    }

    private async Task SignInAsync()
    {
        btnSignIn.Enabled = false;
        try
        {
            await _authentication.SignInAsync(txtUsername.Text, txtPassword.Text);
            DialogResult = DialogResult.OK;
        }
        catch (DomainException exception)
        {
            labelError.Text = exception.Message;
            txtPassword.Text = string.Empty;
            txtPassword.Focus();
        }
        catch (Exception exception)
        {
            _presenter.Present(exception, this);
        }
        finally
        {
            btnSignIn.Enabled = true;
        }
    }
}
