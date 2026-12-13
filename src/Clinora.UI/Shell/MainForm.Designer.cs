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
        this.btnSignOut = new DevExpress.XtraBars.BarButtonItem();
        this.btnCloseAll = new DevExpress.XtraBars.BarButtonItem();
        this.btnAccount = new DevExpress.XtraBars.BarButtonItem();
        this.btnNewPatient = new DevExpress.XtraBars.BarButtonItem();
        this.btnNewAppointment = new DevExpress.XtraBars.BarButtonItem();
        this.menuUser = new DevExpress.XtraBars.BarSubItem();
        this.editSearch = new DevExpress.XtraBars.BarEditItem();
        this.repositorySearch = new DevExpress.XtraEditors.Repository.RepositoryItemButtonEdit();
        this.groupSearch = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.itemUser = new DevExpress.XtraBars.BarStaticItem();
        this.itemAi = new DevExpress.XtraBars.BarStaticItem();
        this.pageHome = new DevExpress.XtraBars.Ribbon.RibbonPage();
        this.groupView = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.groupQuick = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
        this.statusBar = new DevExpress.XtraBars.Ribbon.RibbonStatusBar();
        this.accordion = new DevExpress.XtraBars.Navigation.AccordionControl();
        this.documentManager = new DevExpress.XtraBars.Docking2010.DocumentManager(this.components);
        this.tabbedView = new DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.ribbon)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.repositorySearch)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.accordion)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).BeginInit();
        this.SuspendLayout();
        this.ribbon.ExpandCollapseItem.Id = 0;
        this.ribbon.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.OfficeUniversal;
        this.ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
        this.ribbon.ShowItemCaptionsInCaptionBar = true;
        this.ribbon.ShowPageHeadersMode = DevExpress.XtraBars.Ribbon.ShowPageHeadersMode.Hide;
        this.ribbon.ShowExpandCollapseButton = DevExpress.Utils.DefaultBoolean.False;
        this.ribbon.ShowToolbarCustomizeItem = false;
        this.ribbon.Toolbar.ShowCustomizeItem = false;
        this.ribbon.ToolbarLocation = DevExpress.XtraBars.Ribbon.RibbonQuickAccessToolbarLocation.Hidden;
        this.ribbon.Items.AddRange(new DevExpress.XtraBars.BarItem[] { this.ribbon.ExpandCollapseItem, this.btnSignOut, this.btnCloseAll, this.itemUser, this.itemAi, this.btnAccount, this.btnNewPatient, this.btnNewAppointment, this.menuUser, this.editSearch });
        this.ribbon.MaxItemId = 10;
        this.ribbon.RepositoryItems.AddRange(new DevExpress.XtraEditors.Repository.RepositoryItem[] { this.repositorySearch });
        this.ribbon.CaptionBarItemLinks.Add(this.menuUser);
        this.ribbon.Name = "ribbon";
        this.ribbon.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] { this.pageHome });
        this.ribbon.StatusBar = this.statusBar;
        this.btnSignOut.Caption = "Oturumu Kapat";
        this.btnSignOut.Id = 1;
        this.btnSignOut.Name = "btnSignOut";
        this.btnCloseAll.Caption = "Tüm Sekmeleri Kapat";
        this.btnCloseAll.Id = 2;
        this.btnCloseAll.Name = "btnCloseAll";
        this.btnAccount.Caption = "Hesap Ayarları";
        this.btnAccount.Id = 5;
        this.btnAccount.Name = "btnAccount";
        this.btnNewPatient.Caption = "Yeni Hasta";
        this.btnNewPatient.Id = 6;
        this.btnNewPatient.Name = "btnNewPatient";
        this.btnNewAppointment.Caption = "Yeni Randevu";
        this.btnNewAppointment.Id = 7;
        this.btnNewAppointment.Name = "btnNewAppointment";
        this.menuUser.Caption = "Kullanıcı";
        this.menuUser.Id = 8;
        this.menuUser.Name = "menuUser";
        this.menuUser.PaintStyle = DevExpress.XtraBars.BarItemPaintStyle.CaptionGlyph;
        this.editSearch.Edit = this.repositorySearch;
        this.editSearch.EditWidth = 380;
        this.editSearch.Id = 9;
        this.editSearch.Name = "editSearch";
        this.repositorySearch.AutoHeight = false;
        this.repositorySearch.Buttons.Clear();
        this.repositorySearch.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Search) });
        this.repositorySearch.Name = "repositorySearch";
        this.repositorySearch.NullValuePrompt = "Hasta ara (ad, protokol veya T.C. no)";
        this.repositorySearch.NullValuePromptShowForEmptyValue = true;
        this.menuUser.LinksPersistInfo.AddRange(new DevExpress.XtraBars.LinkPersistInfo[] { new DevExpress.XtraBars.LinkPersistInfo(this.btnAccount), new DevExpress.XtraBars.LinkPersistInfo(this.btnSignOut, true) });
        this.itemUser.Id = 3;
        this.itemUser.Name = "itemUser";
        this.itemAi.Alignment = DevExpress.XtraBars.BarItemLinkAlignment.Right;
        this.itemAi.Id = 4;
        this.itemAi.Name = "itemAi";
        this.pageHome.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] { this.groupQuick, this.groupSearch, this.groupView });
        this.pageHome.Name = "pageHome";
        this.pageHome.Text = "Ana Sayfa";
        this.groupView.ItemLinks.Add(this.btnCloseAll);
        this.groupView.Name = "groupView";
        this.groupView.Text = "Görünüm";
        this.groupQuick.ItemLinks.Add(this.btnNewPatient);
        this.groupQuick.ItemLinks.Add(this.btnNewAppointment);
        this.groupQuick.Name = "groupQuick";
        this.groupQuick.Text = "Hızlı İşlemler";
        this.groupSearch.ItemLinks.Add(this.editSearch);
        this.groupSearch.Name = "groupSearch";
        this.groupSearch.Text = "Hasta Arama";
        this.statusBar.ItemLinks.Add(this.itemUser);
        this.statusBar.ItemLinks.Add(this.itemAi);
        this.statusBar.Name = "statusBar";
        this.statusBar.Ribbon = this.ribbon;
        this.accordion.Dock = System.Windows.Forms.DockStyle.Left;
        this.accordion.Name = "accordion";
        this.accordion.Size = new System.Drawing.Size(220, 600);
        this.documentManager.ContainerControl = this;
        this.documentManager.MenuManager = this.ribbon;
        this.documentManager.View = this.tabbedView;
        this.tabbedView.DocumentGroupProperties.ClosePageButtonShowMode = DevExpress.XtraTab.ClosePageButtonShowMode.InAllTabPageHeaders;
        this.documentManager.ViewCollection.AddRange(new DevExpress.XtraBars.Docking2010.Views.BaseView[] { this.tabbedView });
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(1280, 760);
        this.Controls.Add(this.accordion);
        this.Controls.Add(this.statusBar);
        this.Controls.Add(this.ribbon);
        this.Name = "MainForm";
        this.Ribbon = this.ribbon;
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.StatusBar = this.statusBar;
        this.Text = "Clinora - Klinik Yönetimi";
        this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
        ((System.ComponentModel.ISupportInitialize)(this.ribbon)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.repositorySearch)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.accordion)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.documentManager)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.tabbedView)).EndInit();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    private DevExpress.XtraBars.Ribbon.RibbonControl ribbon;
    private DevExpress.XtraBars.BarButtonItem btnSignOut;
    private DevExpress.XtraBars.BarButtonItem btnCloseAll;
    private DevExpress.XtraBars.BarButtonItem btnAccount;
    private DevExpress.XtraBars.BarButtonItem btnNewPatient;
    private DevExpress.XtraBars.BarButtonItem btnNewAppointment;
    private DevExpress.XtraBars.BarSubItem menuUser;
    private DevExpress.XtraBars.BarStaticItem itemUser;
    private DevExpress.XtraBars.BarStaticItem itemAi;
    private DevExpress.XtraBars.Ribbon.RibbonPage pageHome;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupView;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupQuick;
    private DevExpress.XtraBars.Ribbon.RibbonPageGroup groupSearch;
    private DevExpress.XtraBars.BarEditItem editSearch;
    private DevExpress.XtraEditors.Repository.RepositoryItemButtonEdit repositorySearch;
    private DevExpress.XtraBars.Ribbon.RibbonStatusBar statusBar;
    private DevExpress.XtraBars.Navigation.AccordionControl accordion;
    private DevExpress.XtraBars.Docking2010.DocumentManager documentManager;
    private DevExpress.XtraBars.Docking2010.Views.Tabbed.TabbedView tabbedView;
}
