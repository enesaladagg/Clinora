namespace Clinora.UI.Shell;

partial class LockForm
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
        this.layoutMain = new DevExpress.XtraLayout.LayoutControl();
        this.layoutMainRoot = new DevExpress.XtraLayout.LayoutControlGroup();
        this.txtUser = new DevExpress.XtraEditors.TextEdit();
        this.itemTxtUser = new DevExpress.XtraLayout.LayoutControlItem();
        this.txtPassword = new DevExpress.XtraEditors.ButtonEdit();
        this.itemTxtPassword = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnSave = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnSave = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnCancel = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnCancel = new DevExpress.XtraLayout.LayoutControlItem();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtUser.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtUser)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtPassword)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.txtUser.Name = "txtUser";
        this.txtUser.Properties.ReadOnly = true;
        this.txtUser.TabStop = false;
        this.txtUser.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.txtUser);
        this.txtPassword.Name = "txtPassword";
        this.txtPassword.Properties.UseSystemPasswordChar = true;
        this.txtPassword.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.txtPassword);
        this.btnSave.Name = "btnSave";
        this.btnSave.Text = "Kilidi Aç";
        this.btnSave.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnSave);
        this.btnCancel.Name = "btnCancel";
        this.btnCancel.Text = "Oturumu Kapat";
        this.btnCancel.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnCancel);
        this.itemTxtUser.Control = this.txtUser;
        this.itemTxtUser.Name = "itemTxtUser";
        this.itemTxtUser.Text = "Kullanıcı";
        this.itemTxtUser.OptionsTableLayoutItem.RowIndex = 0;
        this.itemTxtUser.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTxtUser.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemTxtPassword.Control = this.txtPassword;
        this.itemTxtPassword.Name = "itemTxtPassword";
        this.itemTxtPassword.Text = "Parola";
        this.itemTxtPassword.OptionsTableLayoutItem.RowIndex = 1;
        this.itemTxtPassword.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTxtPassword.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemBtnSave.Control = this.btnSave;
        this.itemBtnSave.Name = "itemBtnSave";
        this.itemBtnSave.TextVisible = false;
        this.itemBtnSave.OptionsTableLayoutItem.RowIndex = 3;
        this.itemBtnSave.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnCancel.Control = this.btnCancel;
        this.itemBtnCancel.Name = "itemBtnCancel";
        this.itemBtnCancel.TextVisible = false;
        this.itemBtnCancel.OptionsTableLayoutItem.RowIndex = 3;
        this.itemBtnCancel.OptionsTableLayoutItem.ColumnIndex = 1;
        this.layoutMainRoot.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutMainRoot.GroupBordersVisible = false;
        this.layoutMainRoot.Name = "layoutMainRoot";
        this.layoutMainRoot.TextVisible = false;
        this.layoutMainRoot.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 50D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 50D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 30D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 30D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemTxtUser, this.itemTxtPassword, this.itemBtnSave, this.itemBtnCancel });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.errorProvider.ContainerControl = this;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(460, 170);
        this.Controls.Add(this.layoutMain);
        this.ControlBox = false;
        this.Name = "LockForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Oturum Kilitlendi";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtUser.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtUser)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtPassword)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.TextEdit txtUser;
    private DevExpress.XtraLayout.LayoutControlItem itemTxtUser;
    private DevExpress.XtraEditors.ButtonEdit txtPassword;
    private DevExpress.XtraLayout.LayoutControlItem itemTxtPassword;
    private DevExpress.XtraEditors.SimpleButton btnSave;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnSave;
    private DevExpress.XtraEditors.SimpleButton btnCancel;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnCancel;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
}
