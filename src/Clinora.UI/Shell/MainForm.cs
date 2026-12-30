using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Docking2010.Views;
using DevExpress.XtraBars.Docking2010.Views.Tabbed;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.UI.Shell;

public partial class MainForm : RibbonForm
{
    private const int DefaultIdleMinutes = 10;

    private static readonly Dictionary<string, string> NavigationIcons = new()
    {
        ["dashboard"] = "dashboard",
        ["today"] = "today",
        ["patients"] = "patients",
        ["calendar"] = "calendar",
        ["treatments"] = "clipboard",
        ["laboratory"] = "flask",
        ["imaging"] = "scan",
        ["aireports"] = "sparkle",
        ["doctors"] = "doctor",
        ["departments"] = "building",
        ["staff"] = "staff",
        ["audit"] = "shield",
        ["settings"] = "settings",
    };

    private readonly IServiceScopeFactory _scopes;
    private readonly IUserSessionContext _session;
    private readonly IAIAnalysisService _ai;
    private readonly IDialogFactory _dialogs;
    private readonly IdleWatch _idle;
    private readonly Dictionary<string, (BaseDocument Document, IServiceScope Scope)> _open = [];

    public MainForm(
        IServiceScopeFactory scopes, IUserSessionContext session, IAIAnalysisService ai,
        IDialogFactory dialogs, IConfiguration configuration, TimeProvider time)
    {
        _dialogs = dialogs;
        _idle = new IdleWatch(TimeSpan.FromMinutes(configuration.GetValue("Security:IdleLockMinutes", DefaultIdleMinutes)), time);
        _idle.Idle += (_, _) => Lock();
        _scopes = scopes;
        _session = session;
        _ai = ai;
        InitializeComponent();
        IconOptions.Icon = Branding.AppIcon;
        ShowTitle();
        btnCloseAll.ImageOptions.SvgImage = Icons.Get("tabs");
        btnAccount.ImageOptions.SvgImage = Icons.Get("settings");
        btnSignOut.ImageOptions.SvgImage = Icons.Get("logout");
        StyleShell();
        BuildNavigation();
        BuildQuickActions();
        ShowUser();

        btnSignOut.ItemClick += (_, _) => SignOut();
        btnLeave.Click += (_, _) => SignOut();
        btnAccount.ItemClick += (_, _) => OpenModule("settings");
        btnUser.Click += (_, _) => popupUser.ShowPopup(btnUser.PointToScreen(new Point(0, btnUser.Height)));
        btnQuickPatient.Click += (_, _) => CreateIn("patients");
        btnQuickAppointment.Click += (_, _) => CreateIn("calendar");
        btnCollapse.Click += (_, _) => Collapse(!_collapsed);
        editSearch.KeyDown += OnSearchKeyDown;
        btnCloseAll.ItemClick += (_, _) => tabbedView.Controller.CloseAll();
        tabbedView.DocumentClosed += (_, e) =>
        {
            Forget(e.Document);
            ShowActive();
        };
        tabbedView.DocumentActivated += (_, e) =>
        {
            ShowActive();
            (e.Document.Control as BaseModuleControl)?.RefreshIfStale();
        };
    }

    private readonly Dictionary<string, AccordionControlElement> _navigation = [];
    private bool _collapsed;
    private bool _locked;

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
        WindowFrame.ShowTaskbarIcon(this, Branding.AppIcon);
        // Reception has no dashboard and starts with today's list.
        if (OpenModule("dashboard") is null)
        {
            OpenModule("today");
        }

        _idle.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _idle.Dispose();
        foreach (var (_, scope) in _open.Values)
        {
            scope.Dispose();
        }

        _open.Clear();
        base.OnFormClosed(e);
    }

    /// <summary>
    /// The skin draws the window icon small and far from the text, so the logo is part of the title itself.
    /// The taskbar keeps using the icon of the program.
    /// </summary>
    private void ShowTitle()
    {
        var size = LogicalToDeviceUnits(26);
        var gap = LogicalToDeviceUnits(8);
        var images = new DevExpress.Utils.ImageCollection { ImageSize = new Size(size + gap, size) };
        using (var mark = Branding.CreateMark(size))
        {
            var logo = new Bitmap(size + gap, size);
            using (var graphics = Graphics.FromImage(logo))
            {
                graphics.DrawImage(mark, 0, 0, size, size);
            }

            images.AddImage(logo, "logo");
        }

        Disposed += (_, _) => images.Dispose();
        HtmlImages = images;
        IconOptions.ShowIcon = false;
        HtmlText = "<image=logo><size=+2>Clinora</size>";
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
                item.ImageOptions.SvgImage = Icons.Get(NavigationIcons[module.Key], ClinoraTheme.Slate);
                item.Hint = module.Title;
                _navigation.Add(module.Key, item);
                item.ImageOptions.SvgImageSize = new Size(20, 20);
                item.Click += (_, _) => OpenModule(module.Key);
                groupElement.Elements.Add(item);
            }

            accordion.Elements.Add(groupElement);
        }

        accordion.EndUpdate();
    }

    private void BuildQuickActions()
    {
        btnQuickPatient.Visible = _session.Has(Permission.RegisterPatients);
        btnQuickAppointment.Visible = _session.Has(Permission.ManageAppointments);
        // A column keeps its room when its button is hidden, so it is closed too.
        header.Columns[header.GetColumn(btnQuickPatient)].Visible = btnQuickPatient.Visible;
        header.Columns[header.GetColumn(btnQuickAppointment)].Visible = btnQuickAppointment.Visible;
        editSearch.Visible = _session.Has(Permission.ViewPatients);
    }

    /// <summary>Colours and fonts of the frame around the screens.</summary>
    private void StyleShell()
    {
        foreach (var panel in new Control[] { header, sidebar, sidebarTop, sidebarBottom })
        {
            panel.BackColor = ClinoraTheme.Surface;
        }

        accordion.BackColor = ClinoraTheme.Surface;
        accordion.Appearance.AccordionControl.BackColor = ClinoraTheme.Surface;
        accordion.Appearance.AccordionControl.Options.UseBackColor = true;
        ClinoraTheme.Use(accordion.Appearance.Group.Normal, ClinoraTheme.MetaStrong, ClinoraTheme.Muted);
        ClinoraTheme.Use(accordion.Appearance.Item.Normal, ClinoraTheme.Body, ClinoraTheme.Text);
        accordion.CustomDrawElement += OnDrawElement;
        header.Paint += (_, e) => e.Graphics.FillRectangle(LinePen, 0, header.Height - 1, header.Width, 1);
        sidebar.Paint += DrawSidebarEdge;
        sidebarTop.Paint += DrawSidebarEdge;
        sidebarBottom.Paint += DrawSidebarEdge;
        accordion.Paint += DrawSidebarEdge;

        labelBrand.ImageOptions.Image = Branding.CreateMark(LogicalToDeviceUnits(34));
        labelBrand.ImageAlignToText = ImageAlignToText.LeftCenter;
        labelBrand.IndentBetweenImageAndText = LogicalToDeviceUnits(10);
        ClinoraTheme.Use(labelBrand.Appearance, new Font("Segoe UI Semibold", 14F), ClinoraTheme.Ink);
        btnCollapse.ImageOptions.SvgImage = Icons.Get("menu", ClinoraTheme.Slate);
        btnCollapse.ImageOptions.SvgImageSize = new Size(20, 20);
        btnCollapse.AccessibleName = "Menüyü daralt veya genişlet";
        btnLeave.ImageOptions.SvgImage = Icons.Get("logout", ClinoraTheme.Slate);
        btnLeave.ImageOptions.SvgImageSize = new Size(20, 20);
        btnLeave.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        btnLeave.ImageOptions.ImageToTextIndent = 12;
        pillAi.BehindColor = ClinoraTheme.Surface;

        btnQuickPatient.ImageOptions.SvgImage = Icons.Get("plus");
        btnQuickPatient.ImageOptions.SvgImageSize = new Size(16, 16);
        btnQuickPatient.ImageOptions.ImageToTextAlignment = btnQuickAppointment.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        btnQuickPatient.ImageOptions.ImageToTextIndent = btnQuickAppointment.ImageOptions.ImageToTextIndent = 6;
        foreach (var flat in new[] { btnCollapse, btnLeave })
        {
            flat.Appearance.BackColor = ClinoraTheme.Surface;
            flat.Appearance.Options.UseBackColor = true;
        }

        btnQuickAppointment.ImageOptions.SvgImage = Icons.Get("calendar");
        btnQuickAppointment.ImageOptions.SvgImageSize = new Size(16, 16);
        editSearch.Properties.ContextImageOptions.SvgImage = Icons.Get("search", ClinoraTheme.Muted);
        editSearch.Properties.ContextImageOptions.SvgImageSize = new Size(18, 18);
        editSearch.AccessibleName = "Hasta ara";
    }

    private static readonly SolidBrush LinePen = new(ClinoraTheme.Border);

    private static void DrawSidebarEdge(object? sender, PaintEventArgs e)
    {
        var part = (Control)sender!;
        e.Graphics.FillRectangle(LinePen, part.Width - 1, 0, 1, part.Height);
    }

    // The open screen carries a soft fill and an accent bar, so the menu always says where the user is.
    private void OnDrawElement(object sender, CustomDrawElementEventArgs e)
    {
        if (e.Element.Style != ElementStyle.Item || e.Element != accordion.SelectedElement)
        {
            return;
        }

        var bounds = e.ObjectInfo.HeaderBounds;
        bounds.Inflate(-LogicalToDeviceUnits(8), -LogicalToDeviceUnits(1));
        BadgePainter.Fill(e.Cache, bounds, LogicalToDeviceUnits(8), ClinoraTheme.PrimaryTint);
        var bar = new Rectangle(bounds.X, bounds.Y + bounds.Height / 4, LogicalToDeviceUnits(3), bounds.Height / 2);
        BadgePainter.Fill(e.Cache, bar, bar.Width / 2F, ClinoraTheme.Primary);
        e.Appearance.ForeColor = ClinoraTheme.Primary;
        e.DrawImage();
        e.DrawText();
        e.Handled = true;
    }

    private void Collapse(bool collapsed)
    {
        _collapsed = collapsed;
        // Collapsed, only the icons stay; their hint names the screen.
        accordion.BeginUpdate();
        foreach (var group in accordion.Elements)
        {
            group.Expanded = true;
            group.HeaderVisible = !collapsed;
            foreach (var item in group.Elements)
            {
                item.Text = collapsed ? string.Empty : item.Hint;
            }
        }

        accordion.EndUpdate();
        sidebar.Width = LogicalToDeviceUnits(collapsed ? 64 : 232);
        labelBrand.Visible = pillAi.Visible = !collapsed;
        btnCollapse.Left = collapsed ? (sidebar.Width - btnCollapse.Width) / 2 : sidebar.Width - btnCollapse.Width - LogicalToDeviceUnits(14);
        btnLeave.Text = collapsed ? string.Empty : "Oturumu Kapat";
        btnCollapse.ToolTip = collapsed ? "Menüyü genişlet" : "Menüyü daralt";
    }

    /// <summary>Keeps the heading and the menu in step with the active tab.</summary>
    private void ShowActive()
    {
        var key = _open.FirstOrDefault(p => ReferenceEquals(p.Value.Document, tabbedView.ActiveDocument)).Key;
        var module = ModuleCatalog.All.FirstOrDefault(m => m.Key == key);
        foreach (var (name, element) in _navigation)
        {
            element.ImageOptions.SvgImage = Icons.Get(
                NavigationIcons[name], name == key ? ClinoraTheme.Primary : ClinoraTheme.Slate);
        }

        accordion.SelectedElement = key is null ? null : _navigation[key];
        accordion.Invalidate();
        heading.Title = module?.Title ?? "Clinora";
        heading.Hint = module is null
            ? "Başlamak için soldaki menüden bir ekran seçin"
            : $"{DateTime.Today.ToString("d MMMM dddd", TurkishText.Culture)}  ·  {module.Subtitle}";
    }

    /// <summary>F5 refreshes the open screen, Ctrl+N opens its new-record dialog.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var active = tabbedView.ActiveDocument?.Control;
        switch (keyData)
        {
            case Keys.F5 when active is BaseModuleControl { IsBusy: false } module:
                module.RefreshNow();
                return true;
            case Keys.Control | Keys.N when active is ICreatesRecords creator:
                creator.CreateNew();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    /// <summary>Opens the module and then its new-record dialog, once the tab has been drawn.</summary>
    private void CreateIn(string key)
    {
        if (OpenModule(key) is ICreatesRecords module)
        {
            BeginInvoke(module.CreateNew);
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && sender is ButtonEdit editor)
        {
            e.SuppressKeyPress = true;
            SearchPatients(editor);
        }
    }

    /// <summary>Opens the patient list filtered by the text, from whichever screen the user is on.</summary>
    private void SearchPatients(ButtonEdit editor)
    {
        var text = editor.Text.Trim();
        if (text.Length == 0)
        {
            return;
        }

        editor.EditValue = null;
        if (OpenModule("patients") is Modules.Patients.PatientListControl list)
        {
            list.Search(text);
        }
    }

    private void ShowUser()
    {
        if (_session.Current is { } user)
        {
            btnUser.ShowUser(user.DisplayName, Captions.Of(user.Role));
        }

        (pillAi.Caption, pillAi.Tone) = _ai.PreferredProvider switch
        {
            AiProviderKind.Offline => ("Çevrimdışı Demo Motoru Aktif", Tone.Neutral),
            _ => ("Clinora Asistan çevrimiçi", Tone.Success),
        };
        ShowActive();
    }

    private void SignOut()
    {
        SignOutRequested = true;
        Close();
    }

    /// <summary>Hides every open window behind a password prompt; unsaved work is kept.</summary>
    internal void Lock()
    {
        if (_locked)
        {
            return;
        }

        _locked = true;
        var hidden = Application.OpenForms.Cast<Form>().Where(f => f.Visible).Select(f => (Form: f, f.Opacity)).ToList();
        hidden.ForEach(h => h.Form.Opacity = 0);
        bool unlocked;
        using (var form = _dialogs.Create<LockForm>())
        {
            unlocked = form.ShowDialog(this) == DialogResult.OK;
        }

        if (!unlocked)
        {
            // Dialogs on top have their own message loop and must end before the main window can.
            foreach (var (form, _) in hidden.Where(h => h.Form != this && !h.Form.IsDisposed).Reverse())
            {
                if (form is BaseEditForm editor)
                {
                    // Nobody can answer a question on a window that is hidden behind the lock.
                    editor.DiscardsChanges = true;
                }

                form.DialogResult = DialogResult.Cancel;
                form.Close();
            }

            BeginInvoke(SignOut);
            return;
        }

        hidden.Where(h => !h.Form.IsDisposed).ToList().ForEach(h => h.Form.Opacity = h.Opacity);
        _idle.Touch();
        _locked = false;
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
