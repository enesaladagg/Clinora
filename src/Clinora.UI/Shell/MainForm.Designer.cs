namespace Clinora.UI.Shell;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.ribbon = new DevExpress.XtraBars.Ribbon.RibbonControl();
        this.btnAccount = new DevExpress.XtraBars.BarButtonItem();
        this.btnCloseAll = new DevExpress.XtraBars.BarButtonItem();
        this.btnSignOut = new DevExpress.XtraBars.BarButtonItem();
        this.popupUser = new DevExpress.XtraBars.PopupMenu(this.components);
        this.header = new DevExpress.Utils.Layout.TablePanel();
        this.heading = new Clinora.UI.Shell.PageHeading();
        this.editSearch = new DevExpress.XtraEditors.ButtonEdit();
        this.btnQuickPatient = new DevExpress.XtraEditors.SimpleButton();
        this.btnQuickAppointment = new DevExpress.XtraEditors.SimpleButton();
        this.btnUser = new Clinora.UI.Shell.UserBadge();
        this.sidebar = new DevExpress.XtraEditors.PanelControl();
        this.sidebarTop = new DevExpress.XtraEditors.PanelControl();
        this.labelBrand = new DevExpress.XtraEditors.LabelControl();
        this.btnCollapse = new DevExpress.XtraEditors.SimpleButton();
        this.sidebarBottom = new DevExpress.XtraEditors.PanelControl();
        this.pillAi = new Clinora.UI.Theme.PillLabel();
        this.btnLeave = new DevExpress.XtraEditors.SimpleButton();
        this.accordion = new DevExpress.XtraBars.Navigation.AccordionControl();
        this.documentManager = new DevExpress.XtraBars.Docking2010.DocumentManager(this.components);
        this.tabbedView = new DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.ribbon)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.popupUser)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.header)).BeginInit();
        this.header.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.editSearch.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.sidebar)).BeginInit();
        this.sidebar.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.sidebarTop)).BeginInit();
        this.sidebarTop.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.sidebarBottom)).BeginInit();
        this.sidebarBottom.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.accordion)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).BeginInit();
        this.SuspendLayout();
        this.ribbon.ExpandCollapseItem.Id = 0;
        this.ribbon.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.OfficeUniversal;
        this.ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
        this.ribbon.ShowPageHeadersMode = DevExpress.XtraBars.Ribbon.ShowPageHeadersMode.Hide;
        this.ribbon.ShowExpandCollapseButton = DevExpress.Utils.DefaultBoolean.False;
        this.ribbon.ShowDisplayOptionsMenuButton = DevExpress.Utils.DefaultBoolean.False;
        this.ribbon.ShowToolbarCustomizeItem = false;
        this.ribbon.Toolbar.ShowCustomizeItem = false;
        this.ribbon.ToolbarLocation = DevExpress.XtraBars.Ribbon.RibbonQuickAccessToolbarLocation.Hidden;
        this.ribbon.Name = "ribbon";
        this.ribbon.Items.AddRange(new DevExpress.XtraBars.BarItem[] { this.ribbon.ExpandCollapseItem, this.btnAccount, this.btnCloseAll, this.btnSignOut });
        this.ribbon.MaxItemId = 4;
        this.btnAccount.Caption = "Hesap Ayarları";
        this.btnAccount.Id = 1;
        this.btnAccount.Name = "btnAccount";
        this.btnCloseAll.Caption = "Tüm Sekmeleri Kapat";
        this.btnCloseAll.Id = 2;
        this.btnCloseAll.Name = "btnCloseAll";
        this.btnSignOut.Caption = "Oturumu Kapat";
        this.btnSignOut.Id = 3;
        this.btnSignOut.Name = "btnSignOut";
        this.popupUser.ItemLinks.Add(this.btnAccount);
        this.popupUser.ItemLinks.Add(this.btnCloseAll);
        this.popupUser.ItemLinks.Add(this.btnSignOut, true);
        this.popupUser.Name = "popupUser";
        this.popupUser.Ribbon = this.ribbon;
        this.header.Columns.AddRange(new DevExpress.Utils.Layout.TablePanelColumn[] {
            new DevExpress.Utils.Layout.TablePanelColumn(DevExpress.Utils.Layout.TablePanelEntityStyle.Relative, 100F),
            new DevExpress.Utils.Layout.TablePanelColumn(DevExpress.Utils.Layout.TablePanelEntityStyle.Absolute, 262F),
            new DevExpress.Utils.Layout.TablePanelColumn(DevExpress.Utils.Layout.TablePanelEntityStyle.Absolute, 134F),
            new DevExpress.Utils.Layout.TablePanelColumn(DevExpress.Utils.Layout.TablePanelEntityStyle.Absolute, 144F),
            new DevExpress.Utils.Layout.TablePanelColumn(DevExpress.Utils.Layout.TablePanelEntityStyle.Absolute, 206F) });
        this.header.Rows.AddRange(new DevExpress.Utils.Layout.TablePanelRow[] {
            new DevExpress.Utils.Layout.TablePanelRow(DevExpress.Utils.Layout.TablePanelEntityStyle.Relative, 100F) });
        this.header.Controls.Add(this.heading);
        this.header.Controls.Add(this.editSearch);
        this.header.Controls.Add(this.btnQuickPatient);
        this.header.Controls.Add(this.btnQuickAppointment);
        this.header.Controls.Add(this.btnUser);
        this.header.SetColumn(this.heading, 0);
        this.header.SetColumn(this.editSearch, 1);
        this.header.SetColumn(this.btnQuickPatient, 2);
        this.header.SetColumn(this.btnQuickAppointment, 3);
        this.header.SetColumn(this.btnUser, 4);
        this.header.SetRow(this.heading, 0);
        this.header.SetRow(this.editSearch, 0);
        this.header.SetRow(this.btnQuickPatient, 0);
        this.header.SetRow(this.btnQuickAppointment, 0);
        this.header.SetRow(this.btnUser, 0);
        this.header.Dock = System.Windows.Forms.DockStyle.Top;
        this.header.Name = "header";
        this.header.Padding = new System.Windows.Forms.Padding(20, 0, 12, 0);
        this.header.Size = new System.Drawing.Size(1044, 68);
        this.heading.Dock = System.Windows.Forms.DockStyle.Fill;
        this.heading.Name = "heading";
        this.editSearch.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.editSearch.Name = "editSearch";
        this.editSearch.Properties.AutoHeight = false;
        this.editSearch.Properties.Buttons.Clear();
        this.editSearch.Properties.NullValuePrompt = "Hasta ara: ad, protokol veya T.C. no";
        this.editSearch.Size = new System.Drawing.Size(252, 34);
        this.editSearch.TabIndex = 0;
        this.btnQuickPatient.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.btnQuickPatient.Name = "btnQuickPatient";
        this.btnQuickPatient.Size = new System.Drawing.Size(126, 34);
        this.btnQuickPatient.TabIndex = 1;
        this.btnQuickPatient.Text = "Yeni Hasta";
        this.btnQuickAppointment.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.btnQuickAppointment.Name = "btnQuickAppointment";
        this.btnQuickAppointment.Size = new System.Drawing.Size(136, 34);
        this.btnQuickAppointment.TabIndex = 2;
        this.btnQuickAppointment.Text = "Yeni Randevu";
        this.btnUser.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.btnUser.Name = "btnUser";
        this.btnUser.Size = new System.Drawing.Size(200, 48);
        this.btnUser.TabIndex = 3;
        this.sidebar.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        this.sidebar.Controls.Add(this.accordion);
        this.sidebar.Controls.Add(this.sidebarBottom);
        this.sidebar.Controls.Add(this.sidebarTop);
        this.sidebar.Dock = System.Windows.Forms.DockStyle.Left;
        this.sidebar.Name = "sidebar";
        this.sidebar.Size = new System.Drawing.Size(232, 700);
        this.sidebarTop.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        this.sidebarTop.Controls.Add(this.labelBrand);
        this.sidebarTop.Controls.Add(this.btnCollapse);
        this.sidebarTop.Dock = System.Windows.Forms.DockStyle.Top;
        this.sidebarTop.Name = "sidebarTop";
        this.sidebarTop.Size = new System.Drawing.Size(232, 68);
        this.labelBrand.Location = new System.Drawing.Point(18, 16);
        this.labelBrand.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        this.labelBrand.Name = "labelBrand";
        this.labelBrand.Size = new System.Drawing.Size(150, 36);
        this.labelBrand.Text = "Clinora";
        this.btnCollapse.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        this.btnCollapse.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.UltraFlat;
        this.btnCollapse.Location = new System.Drawing.Point(184, 17);
        this.btnCollapse.Name = "btnCollapse";
        this.btnCollapse.Size = new System.Drawing.Size(34, 34);
        this.btnCollapse.TabStop = false;
        this.btnCollapse.ToolTip = "Menüyü daralt";
        this.sidebarBottom.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        this.sidebarBottom.Controls.Add(this.pillAi);
        this.sidebarBottom.Controls.Add(this.btnLeave);
        this.sidebarBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
        this.sidebarBottom.Name = "sidebarBottom";
        this.sidebarBottom.Size = new System.Drawing.Size(232, 96);
        this.pillAi.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.pillAi.Location = new System.Drawing.Point(14, 8);
        this.pillAi.Name = "pillAi";
        this.pillAi.Size = new System.Drawing.Size(212, 28);
        this.btnLeave.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        this.btnLeave.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.UltraFlat;
        this.btnLeave.Location = new System.Drawing.Point(10, 46);
        this.btnLeave.Name = "btnLeave";
        this.btnLeave.Size = new System.Drawing.Size(212, 38);
        this.btnLeave.Text = "Oturumu Kapat";
        this.btnLeave.ToolTip = "Oturumu Kapat";
        this.accordion.AllowItemSelection = true;
        this.accordion.Dock = System.Windows.Forms.DockStyle.Fill;
        this.accordion.Name = "accordion";
        this.accordion.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Hidden;
        this.accordion.Size = new System.Drawing.Size(232, 536);
        this.documentManager.ContainerControl = this;
        this.documentManager.MenuManager = this.ribbon;
        this.documentManager.View = this.tabbedView;
        this.tabbedView.DocumentGroupProperties.ClosePageButtonShowMode = DevExpress.XtraTab.ClosePageButtonShowMode.InAllTabPageHeaders;
        this.documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] { this.tabbedView });
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(1280, 760);
        this.Controls.Add(this.header);
        this.Controls.Add(this.sidebar);
        this.Controls.Add(this.ribbon);
        this.MinimumSize = new System.Drawing.Size(1080, 640);
        this.Name = "MainForm";
        this.Ribbon = this.ribbon;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Clinora";
        this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
        ((System.ComponentModel.ISupportInitialize)(this.ribbon)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.popupUser)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.header)).EndInit();
        this.header.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.editSearch.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.sidebarTop)).EndInit();
        this.sidebarTop.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.sidebarBottom)).EndInit();
        this.sidebarBottom.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.accordion)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.sidebar)).EndInit();
        this.sidebar.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private DevExpress.XtraBars.Ribbon.RibbonControl ribbon;
    private DevExpress.XtraBars.BarButtonItem btnAccount;
    private DevExpress.XtraBars.BarButtonItem btnCloseAll;
    private DevExpress.XtraBars.BarButtonItem btnSignOut;
    private DevExpress.XtraBars.PopupMenu popupUser;
    private DevExpress.Utils.Layout.TablePanel header;
    private Clinora.UI.Shell.PageHeading heading;
    private DevExpress.XtraEditors.ButtonEdit editSearch;
    private DevExpress.XtraEditors.SimpleButton btnQuickPatient;
    private DevExpress.XtraEditors.SimpleButton btnQuickAppointment;
    private Clinora.UI.Shell.UserBadge btnUser;
    private DevExpress.XtraEditors.PanelControl sidebar;
    private DevExpress.XtraEditors.PanelControl sidebarTop;
    private DevExpress.XtraEditors.LabelControl labelBrand;
    private DevExpress.XtraEditors.SimpleButton btnCollapse;
    private DevExpress.XtraEditors.PanelControl sidebarBottom;
    private Clinora.UI.Theme.PillLabel pillAi;
    private DevExpress.XtraEditors.SimpleButton btnLeave;
    private DevExpress.XtraBars.Navigation.AccordionControl accordion;
    private DevExpress.XtraBars.Docking2010.DocumentManager documentManager;
    private DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView tabbedView;
}
