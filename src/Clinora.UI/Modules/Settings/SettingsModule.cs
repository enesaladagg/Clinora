using Clinora.Business.AI.Contracts;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Exceptions;
using Clinora.UI.Bootstrap;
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
        "Hastanın kendi adı, kimlik numarası, telefonu ve adresi gönderilmeden önce gizlenir.\n" +
        "Notta geçen başka kişilerin adları gizlenemeyebilir; bu yüzden ücretsiz servislerle yalnızca kurgusal veri kullanın.";

    private const string OfflinePrivacy =
        "Şu an çevrimdışı motor kullanılıyor: hesaplama bu bilgisayarda yapılır, hiçbir hasta bilgisi dışarı gönderilmez.\n" +
        "Otomatik öneri yalnızca bir yapay zekâ servisi bağlandığında çalışır.";

    private readonly IAccountSettingsService _settings;
    private readonly IAuthenticationService _authentication;
    private readonly IAIAnalysisService _ai;
    private readonly IUserSessionContext _session;
    private readonly UserPreferences _preferences;

    public SettingsModule(
        IAccountSettingsService settings,
        IAuthenticationService authentication,
        IAIAnalysisService ai,
        IUserSessionContext session,
        UserPreferences preferences,
        ExceptionPresenter presenter)
    {
        _session = session;
        _preferences = preferences;
        _settings = settings;
        _authentication = authentication;
        _ai = ai;
        InitializeComponent();
        Attach(presenter);

        labelRules.Text = PasswordRules;
        var remote = ai.PreferredProvider != Entities.Enums.AiProviderKind.Offline;
        labelPrivacy.Text = remote ? Privacy : OfflinePrivacy;
        checkAutomaticAi.Enabled = remote;
        if (!remote)
        {
            checkAutomaticAi.Properties.Caption = "Ben yazarken otomatik öneri hazırla (yapay zekâ servisi bağlı değil)";
        }

        checkAutomaticAi.Checked = preferences.AutomaticAi;
        checkAutomaticAi.CheckedChanged += (_, _) => _preferences.AutomaticAi = checkAutomaticAi.Checked;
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

        // Only the treating doctor works with the assistant.
        itemCheckAutomaticAi.Visibility = _session.Has(Permission.UseAi)
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
        txtAi.Text = _ai.PreferredProvider switch
        {
            Entities.Enums.AiProviderKind.Gemini => "Clinora Asistan (Gemini, yedek: Groq ve çevrimdışı kurallar)",
            Entities.Enums.AiProviderKind.Groq => "Clinora Asistan (Groq, yedek: çevrimdışı kurallar)",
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
        => BeginInvoke(() => Toast.Success(this, message));
}
