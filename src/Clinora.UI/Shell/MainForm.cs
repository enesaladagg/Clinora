using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010.Views;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.UI.Shell;

public partial class MainForm : RibbonForm
{
    private static readonly Dictionary<string, string> NavigationIcons = new()
    {
        ["dashboard"] = "dashboard",
        ["today"] = "login",
        ["patients"] = "patients",
        ["calendar"] = "calendar",
        ["treatments"] = "clipboard",
        ["aireports"] = "sparkle",
        ["doctors"] = "doctor",
        ["departments"] = "building",
        ["staff"] = "staff",
    };

    private readonly IServiceScopeFactory _scopes;
    private readonly IUserSessionContext _session;
    private readonly IAIAnalysisService _ai;
    private readonly IDialogFactory _dialogs;
    private readonly Dictionary<string, (BaseDocument Document, IServiceScope Scope)> _open = [];

    public MainForm(
        IServiceScopeFactory scopes, IUserSessionContext session, IAIAnalysisService ai, IDialogFactory dialogs)
    {
        _dialogs = dialogs;
        _scopes = scopes;
        _session = session;
        _ai = ai;
        InitializeComponent();
        IconOptions.Icon = Branding.AppIcon;
        btnCloseAll.ImageOptions.SvgImage = Icons.Get("tabs");
        btnPassword.ImageOptions.SvgImage = Icons.Get("key");
        btnSignOut.ImageOptions.SvgImage = Icons.Get("logout");
        BuildNavigation();
        ShowStatus();

        btnSignOut.ItemClick += OnSignOut;
        btnPassword.ItemClick += OnChangePassword;
        btnCloseAll.ItemClick += (_, _) => tabbedView.Controller.CloseAll();
        tabbedView.DocumentClosed += (_, e) => Forget(e.Document);
        tabbedView.DocumentActivated += (_, e) => (e.Document.Control as BaseModuleControl)?.RefreshIfStale();
    }

    public bool SignOutRequested { get; private set; }

    /// <summary>Opens a module, or activates its tab when it is already open.</summary>
    public Control? OpenModule(string key)
    {
        var module = ModuleCatalog.All.FirstOrDefault(m => m.Key == key);
        if (module is null || !_session.Has(module.Permission))
        {
            return null;
        }

        if (_open.TryGetValue(key, out var existing))
        {
            BringForward(existing.Document);
            return existing.Document.Control;
        }

        // Each document lives in its own service scope and releases it when closed.
        var scope = _scopes.CreateScope();
        var control = (Control)ActivatorUtilities.CreateInstance(scope.ServiceProvider, module.ControlType);
        var document = tabbedView.AddDocument(control);
        document.Caption = module.Title;
        _open.Add(key, (document, scope));
        BringForward(document);
        return control;
    }

    private void BringForward(BaseDocument document)
    {
        tabbedView.Controller.Select((Document)document);
        tabbedView.Controller.Activate(document);
        // Focus must be inside the tab: a closing wait overlay restores it, and the tab follows focus.
        document.Control.Focus();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Reception has no dashboard and starts with today's list.
        if (OpenModule("dashboard") is null)
        {
            OpenModule("today");
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (var (_, scope) in _open.Values)
        {
            scope.Dispose();
        }

        _open.Clear();
        base.OnFormClosed(e);
    }

    private void BuildNavigation()
    {
        accordion.BeginUpdate();
        foreach (var group in ModuleCatalog.All.Where(m => _session.Has(m.Permission)).GroupBy(m => m.Group))
        {
            var groupElement = new AccordionControlElement(ElementStyle.Group) { Text = group.Key, Expanded = true };
            foreach (var module in group)
            {
                var item = new AccordionControlElement(ElementStyle.Item) { Text = module.Title, Name = module.Key };
                item.ImageOptions.SvgImage = Icons.Get(NavigationIcons[module.Key]);
                item.ImageOptions.SvgImageSize = new Size(18, 18);
                item.Click += (_, _) => OpenModule(module.Key);
                groupElement.Elements.Add(item);
            }

            accordion.Elements.Add(groupElement);
        }

        accordion.EndUpdate();
    }

    private void ShowStatus()
    {
        var user = _session.Current;
        if (user is not null)
        {
            itemUser.Caption = $"{user.DisplayName} ({Captions.Of(user.Role)})";
        }

        itemAi.Caption = _ai.PreferredProvider switch
        {
            AiProviderKind.Gemini => "AI: Gemini",
            AiProviderKind.Groq => "AI: Groq",
            _ => "Çevrimdışı Demo Motoru Aktif",
        };
    }

    private void OnChangePassword(object sender, ItemClickEventArgs e)
    {
        using var form = _dialogs.Create<ChangePasswordForm>();
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            XtraMessageBox.Show(this, "Parolanız değiştirildi.", "Bilgi");
        }
    }

    private void OnSignOut(object sender, ItemClickEventArgs e)
    {
        SignOutRequested = true;
        Close();
    }

    private void Forget(BaseDocument document)
    {
        var entry = _open.FirstOrDefault(pair => ReferenceEquals(pair.Value.Document, document));
        if (entry.Key is not null)
        {
            _open.Remove(entry.Key);
            entry.Value.Scope.Dispose();
        }
    }
}
