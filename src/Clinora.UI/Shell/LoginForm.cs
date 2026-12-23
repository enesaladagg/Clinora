using System.IO;
using Clinora.Business;
using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using DevExpress.XtraEditors.Controls;

namespace Clinora.UI.Shell;

public partial class LoginForm : BaseEditForm
{
    // Only the user name is remembered, never the password.
    private static readonly string LastUserFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Clinora", "son-kullanici.txt");

    private readonly IAuthenticationService _authentication;
    private readonly ExceptionPresenter _presenter;
    private readonly IDatabaseStartup _startup;
    private readonly System.Windows.Forms.Timer _health = new() { Interval = 10_000 };
    private readonly PasswordReveal _reveal;
    private bool _errorShown;

    public LoginForm(IAuthenticationService authentication, IDatabaseStartup startup, ExceptionPresenter presenter)
    {
        _authentication = authentication;
        _presenter = presenter;
        InitializeComponent();
        Attach(presenter);
        btnSignIn.Click += OnSignIn;

        _startup = startup;
        ClinoraTheme.Use(labelTitle.Appearance, ClinoraTheme.PageTitle, ClinoraTheme.Ink);
        ClinoraTheme.Use(labelSubtitle.Appearance, ClinoraTheme.Body, ClinoraTheme.Muted);
        labelSubtitle.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        labelError.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        labelError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        labelError.Padding = new Padding(LogicalToDeviceUnits(10), 0, LogicalToDeviceUnits(10), 0);
        btnExit.PaintStyle = PaintStyles.Light;
        BuildCaption();
        foreach (var item in new[] { itemTxtUsername, itemTxtPassword })
        {
            ClinoraTheme.Use(item.AppearanceItemCaption, ClinoraTheme.MetaStrong, ClinoraTheme.Text);
            item.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
            item.MinSize = new Size(1, LogicalToDeviceUnits(66));
            item.MaxSize = new Size(0, LogicalToDeviceUnits(66));
        }

        foreach (var editor in new DevExpress.XtraEditors.TextEdit[] { txtUsername, txtPassword })
        {
            editor.Properties.Appearance.Font = new Font("Segoe UI", 10.5F);
            editor.Properties.Appearance.Options.UseFont = true;
        }

        txtUsername.Properties.NullValuePrompt = "Kullanıcı adınız";
        txtUsername.Properties.ContextImageOptions.SvgImage = Icons.Get("user", ClinoraTheme.Muted);
        txtUsername.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);
        txtPassword.Properties.NullValuePrompt = "Parolanız";
        txtPassword.Properties.ContextImageOptions.SvgImage = Icons.Get("lock", ClinoraTheme.Muted);
        txtPassword.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);

        // Show or hide the typed password; it is hidden again after every attempt.
        _reveal = new PasswordReveal(txtPassword);

        // A user who types a wrong password with Caps Lock on is told why before trying again.
        txtPassword.KeyUp += (_, _) => ShowCapsLockHint();
        txtPassword.Enter += (_, _) => ShowCapsLockHint();
        txtPassword.Leave += (_, _) => ClearHint();
        txtUsername.EditValueChanged += (_, _) => ClearError();
        txtPassword.EditValueChanged += (_, _) => ClearError();
        _health.Tick += (_, _) => _ = CheckHealthAsync();
        Disposed += (_, _) => _health.Dispose();
    }

    /// <summary>
    /// The window has no bar of its own: each half keeps its colour up to the top edge. What the bar did,
    /// moving, minimizing and closing, is done here.
    /// </summary>
    private void BuildCaption()
    {
        captionBar.BackColor = ClinoraTheme.Surface;
        foreach (var (button, icon) in new[] { (btnWindowMinimize, "minus"), (btnWindowClose, "close") })
        {
            button.ImageOptions.SvgImage = Icons.Get(icon, ClinoraTheme.Slate);
            button.ImageOptions.SvgImageSize = new Size(18, 18);
            button.AccessibleName = button.ToolTip;
        }

        btnWindowMinimize.Click += (_, _) => WindowState = FormWindowState.Minimized;
        foreach (var area in new Control[] { brandPanel, captionBar, layoutControl })
        {
            area.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    WindowFrame.Drag(this, area);
                }
            };
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            // Without a bar Windows would also leave out minimizing from the taskbar.
            var parameters = base.CreateParams;
            parameters.Style |= WindowFrame.MinimizeBox | WindowFrame.SystemMenu;
            return parameters;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        WindowFrame.RoundCorners(this);
        // The one action of this window is a step taller than buttons elsewhere.
        var height = LogicalToDeviceUnits(42);
        btnSignIn.MaximumSize = btnSignIn.MinimumSize = new Size(0, height);
        itemBtnSignIn.MaxSize = new Size(0, height + LogicalToDeviceUnits(4));
        itemBtnSignIn.MinSize = new Size(1, height + LogicalToDeviceUnits(4));
    }

    protected override bool HasHeader => false;

    protected override bool RelaxRows => false;

    private async Task CheckHealthAsync()
    {
        bool online;
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            online = await _startup.IsAvailableAsync(limit.Token);
        }
        catch (Exception)
        {
            // Whatever the reason, the honest answer on the card is "not reachable".
            online = false;
        }

        if (!IsDisposed)
        {
            brandPanel.Online = online;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _ = CheckHealthAsync();
        _health.Start();
        var lastUser = ReadLastUser();
        checkRemember.Checked = lastUser.Length > 0;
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
            SaveLastUser(checkRemember.Checked ? txtUsername.Text.Trim() : string.Empty);
            DialogResult = DialogResult.OK;
        }
        catch (DomainException exception)
        {
            SetBusy(false);
            // Clearing the password raises a change event, so the message is shown after it.
            txtPassword.Text = string.Empty;
            _reveal.Show(false);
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

    private void ShowError(string message)
    {
        _errorShown = true;
        ShowNote(message, Tone.Danger);
    }

    private void ClearError()
    {
        if (_errorShown)
        {
            _errorShown = false;
            ShowNote(string.Empty, Tone.Neutral);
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

        ShowNote(IsKeyLocked(Keys.CapsLock) ? "Caps Lock açık." : string.Empty, Tone.Warning);
    }

    private void ClearHint()
    {
        if (!_errorShown)
        {
            ShowNote(string.Empty, Tone.Neutral);
        }
    }

    private void ShowNote(string text, Tone tone)
    {
        labelError.Appearance.BackColor = text.Length == 0 ? Color.Empty : tone.Back;
        labelError.Appearance.ForeColor = tone.Fore;
        labelError.Appearance.Options.UseBackColor = text.Length > 0;
        labelError.Appearance.Options.UseForeColor = true;
        labelError.Text = text;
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
