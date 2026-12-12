using System.IO;
using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors.Controls;

namespace Clinora.UI.Shell;

public partial class LoginForm : BaseEditForm
{
    private const string Muted = "#607D8B";

    // Only the user name is remembered, never the password.
    private static readonly string LastUserFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Clinora", "son-kullanici.txt");

    private readonly IAuthenticationService _authentication;
    private readonly ExceptionPresenter _presenter;
    private readonly EditorButton _reveal;
    private bool _errorShown;

    public LoginForm(IAuthenticationService authentication, ExceptionPresenter presenter)
    {
        _authentication = authentication;
        _presenter = presenter;
        InitializeComponent();
        Attach(presenter);
        btnSignIn.Click += OnSignIn;

        labelTitle.ImageOptions.Image = Branding.CreateMark(LogicalToDeviceUnits(60));
        labelTitle.ImageOptions.Alignment = ContentAlignment.MiddleLeft;
        labelTitle.ImageAlignToText = DevExpress.XtraEditors.ImageAlignToText.LeftCenter;
        labelTitle.IndentBetweenImageAndText = LogicalToDeviceUnits(14);
        labelTitle.AllowHtmlString = true;
        labelTitle.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        labelTitle.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        labelTitle.Text = $"<b>Clinora</b><br><size=-7><color={Muted}>Klinik yönetim sistemi · Oturum açın</color></size>";

        txtUsername.Properties.NullValuePrompt = "Kullanıcı adınız";
        txtUsername.Properties.ContextImageOptions.SvgImage = Icons.Get("user", Muted);
        txtUsername.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);
        txtPassword.Properties.NullValuePrompt = "Parolanız";
        txtPassword.Properties.ContextImageOptions.SvgImage = Icons.Get("lock", Muted);
        txtPassword.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);

        // Show or hide the typed password; it is hidden again after every attempt.
        _reveal = new EditorButton(ButtonPredefines.Glyph) { ToolTip = "Parolayı göster" };
        _reveal.ImageOptions.SvgImage = Icons.Get("eye", Muted);
        _reveal.ImageOptions.SvgImageSize = new Size(18, 18);
        txtPassword.Properties.Buttons.Clear();
        txtPassword.Properties.Buttons.Add(_reveal);
        txtPassword.ButtonClick += (_, e) =>
        {
            if (e.Button == _reveal)
            {
                SetPasswordVisible(txtPassword.Properties.UseSystemPasswordChar);
            }
        };

        // A user who types a wrong password with Caps Lock on is told why before trying again.
        txtPassword.KeyUp += (_, _) => ShowCapsLockHint();
        txtPassword.Enter += (_, _) => ShowCapsLockHint();
        txtPassword.Leave += (_, _) => ClearHint();
        txtUsername.EditValueChanged += (_, _) => ClearError();
        txtPassword.EditValueChanged += (_, _) => ClearError();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var lastUser = ReadLastUser();
        if (lastUser.Length > 0)
        {
            txtUsername.Text = lastUser;
            txtPassword.Select();
        }
        else
        {
            txtUsername.Select();
        }
    }

    private void OnSignIn(object? sender, EventArgs e)
    {
        ClearError();
        errorProvider.ClearErrors();
        if (string.IsNullOrWhiteSpace(txtUsername.Text))
        {
            errorProvider.SetError(txtUsername, "Kullanıcı adını yazın.");
            txtUsername.Select();
            return;
        }

        if (string.IsNullOrEmpty(txtPassword.Text))
        {
            errorProvider.SetError(txtPassword, "Parolayı yazın.");
            txtPassword.Select();
            return;
        }

        _ = SignInAsync();
    }

    private async Task SignInAsync()
    {
        SetBusy(true);
        try
        {
            await _authentication.SignInAsync(txtUsername.Text, txtPassword.Text);
            SaveLastUser(txtUsername.Text.Trim());
            DialogResult = DialogResult.OK;
        }
        catch (DomainException exception)
        {
            SetBusy(false);
            // Clearing the password raises a change event, so the message is shown after it.
            txtPassword.Text = string.Empty;
            SetPasswordVisible(false);
            ShowError(exception.Message);
            txtPassword.Select();
        }
        catch (Exception exception)
        {
            _presenter.Present(exception, this);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        btnSignIn.Enabled = !busy;
        txtUsername.Enabled = !busy;
        txtPassword.Enabled = !busy;
        btnSignIn.Text = busy ? "Giriş yapılıyor..." : "Giriş Yap";
        UseWaitCursor = busy;
    }

    private void SetPasswordVisible(bool visible)
    {
        txtPassword.Properties.UseSystemPasswordChar = !visible;
        _reveal.ImageOptions.SvgImage = Icons.Get(visible ? "eye-off" : "eye", Muted);
        _reveal.ToolTip = visible ? "Parolayı gizle" : "Parolayı göster";
    }

    private void ShowError(string message)
    {
        _errorShown = true;
        labelError.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        labelError.Text = message;
    }

    private void ClearError()
    {
        if (_errorShown)
        {
            _errorShown = false;
            labelError.Text = " ";
        }

        if (txtPassword.Focused)
        {
            ShowCapsLockHint();
        }
    }

    private void ShowCapsLockHint()
    {
        if (_errorShown)
        {
            return;
        }

        labelError.Appearance.ForeColor = DXSkinColors.ForeColors.Warning;
        labelError.Text = IsKeyLocked(Keys.CapsLock) ? "Caps Lock açık." : " ";
    }

    private void ClearHint()
    {
        if (!_errorShown)
        {
            labelError.Text = " ";
        }
    }

    private static string ReadLastUser()
    {
        try
        {
            return File.Exists(LastUserFile) ? File.ReadAllText(LastUserFile).Trim() : string.Empty;
        }
        catch (IOException)
        {
            return string.Empty;
        }
        catch (UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private static void SaveLastUser(string userName)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LastUserFile)!);
            File.WriteAllText(LastUserFile, userName);
        }
        catch (IOException)
        {
            // Remembering the name is only a convenience.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
