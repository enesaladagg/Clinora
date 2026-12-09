using Clinora.Business.AI.Contracts;
using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using DevExpress.XtraEditors;

namespace Clinora.UI.Modules.Settings;

/// <summary>
/// The signed-in user's own settings: contact details, password and information about the application.
/// Name and role are changed by the administrator, so they are only shown here.
/// </summary>
public partial class SettingsModule : BaseModuleControl
{
    private const string PasswordRules = "Parola en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.";
    private const string Privacy =
        "Hastaya ait ad, kimlik numarası, telefon ve adres bilgileri yapay zeka servislerine gönderilmez.";

    private readonly IAccountSettingsService _settings;
    private readonly IAuthenticationService _authentication;
    private readonly IAIAnalysisService _ai;

    public SettingsModule(
        IAccountSettingsService settings,
        IAuthenticationService authentication,
        IAIAnalysisService ai,
        ExceptionPresenter presenter)
    {
        _settings = settings;
        _authentication = authentication;
        _ai = ai;
        InitializeComponent();
        Attach(presenter);

        labelRules.Text = PasswordRules;
        labelPrivacy.Text = Privacy;
        btnSaveContact.Click += (_, _) => SaveContact();
        btnChangePassword.Click += (_, _) => ChangePassword();
    }

    // Typed but unsaved text must not be replaced when the user returns to this tab.
    protected override bool RefreshOnActivate => false;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var profile = await _settings.GetProfileAsync(cancellationToken);
        txtName.Text = profile.FullName;
        txtUsername.Text = profile.Username;
        txtRole.Text = Captions.Of(profile.Role);
        txtPosition.Text = profile.Position;
        txtPhone.Text = profile.Phone;
        txtEmail.Text = profile.Email;

        // An account without a person record has no contact details to keep.
        txtPhone.Properties.ReadOnly = !profile.HasPerson;
        txtEmail.Properties.ReadOnly = !profile.HasPerson;
        btnSaveContact.Enabled = profile.HasPerson;

        txtAi.Text = _ai.PreferredProvider switch
        {
            Entities.Enums.AiProviderKind.Gemini => "Gemini AI (yedek: Groq, çevrimdışı kurallar)",
            Entities.Enums.AiProviderKind.Groq => "Groq AI (yedek: çevrimdışı kurallar)",
            _ => "Çevrimdışı demo motoru (internet ve anahtar gerekmez)",
        };
    }

    private void SaveContact()
        => Execute(async cancellationToken =>
        {
            await _settings.SaveContactAsync(
                new ContactModel { Phone = txtPhone.Text, Email = txtEmail.Text }, cancellationToken);
            await LoadDataAsync(cancellationToken);
            Tell("İletişim bilgileriniz kaydedildi.");
        });

    private void ChangePassword()
    {
        // Typed values are read here, on the UI thread, before the work starts.
        var current = txtCurrent.Text;
        var password = txtNew.Text;
        var repeat = txtRepeat.Text;
        Execute(async cancellationToken =>
        {
            if (password != repeat)
            {
                throw new DomainException("Yeni parolalar birbiriyle aynı değil.");
            }

            await _authentication.ChangePasswordAsync(current, password, cancellationToken);
            txtCurrent.Text = txtNew.Text = txtRepeat.Text = string.Empty;
            Tell("Parolanız değiştirildi.");
        });
    }

    // Posted so that the wait panel is gone before the message opens.
    private void Tell(string message)
        => BeginInvoke(() => XtraMessageBox.Show(FindForm(), message, "Bilgi"));
}
