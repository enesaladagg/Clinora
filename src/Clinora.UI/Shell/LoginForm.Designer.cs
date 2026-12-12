namespace Clinora.UI.Shell;

partial class LoginForm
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
        this.layoutControl = new DevExpress.XtraLayout.LayoutControl();
        this.labelTitle = new DevExpress.XtraEditors.LabelControl();
        this.txtUsername = new DevExpress.XtraEditors.TextEdit();
        this.txtPassword = new DevExpress.XtraEditors.ButtonEdit();
        this.labelError = new DevExpress.XtraEditors.LabelControl();
        this.btnSignIn = new DevExpress.XtraEditors.SimpleButton();
        this.btnExit = new DevExpress.XtraEditors.SimpleButton();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        this.rootGroup = new DevExpress.XtraLayout.LayoutControlGroup();
        this.itemTitle = new DevExpress.XtraLayout.LayoutControlItem();
        this.itemUsername = new DevExpress.XtraLayout.LayoutControlItem();
        this.itemPassword = new DevExpress.XtraLayout.LayoutControlItem();
        this.itemError = new DevExpress.XtraLayout.LayoutControlItem();
        this.itemSignIn = new DevExpress.XtraLayout.LayoutControlItem();
        this.itemExit = new DevExpress.XtraLayout.LayoutControlItem();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        this.layoutControl.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.txtUsername.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.rootGroup)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTitle)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemUsername)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemPassword)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemError)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemSignIn)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemExit)).BeginInit();
        this.SuspendLayout();
        this.layoutControl.Controls.Add(this.labelTitle);
        this.layoutControl.Controls.Add(this.txtUsername);
        this.layoutControl.Controls.Add(this.txtPassword);
        this.layoutControl.Controls.Add(this.labelError);
        this.layoutControl.Controls.Add(this.btnSignIn);
        this.layoutControl.Controls.Add(this.btnExit);
        this.layoutControl.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutControl.Name = "layoutControl";
        this.layoutControl.Root = this.rootGroup;
        this.labelTitle.Appearance.Font = new System.Drawing.Font("Segoe UI", 16F);
        this.labelTitle.Appearance.Options.UseFont = true;
        this.labelTitle.Name = "labelTitle";
        this.labelTitle.StyleController = this.layoutControl;
        this.labelTitle.Text = "Clinora Giriş";
        this.txtUsername.Name = "txtUsername";
        this.txtUsername.StyleController = this.layoutControl;
        this.txtUsername.TabIndex = 0;
        this.txtPassword.Name = "txtPassword";
        this.txtPassword.Properties.UseSystemPasswordChar = true;
        this.txtPassword.StyleController = this.layoutControl;
        this.txtPassword.TabIndex = 1;
        this.labelError.Appearance.ForeColor = DevExpress.LookAndFeel.DXSkinColors.ForeColors.Critical;
        this.labelError.Appearance.Options.UseForeColor = true;
        this.labelError.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        this.labelError.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.Vertical;
        this.labelError.Name = "labelError";
        this.labelError.StyleController = this.layoutControl;
        this.labelError.Text = " ";
        this.btnSignIn.Name = "btnSignIn";
        this.btnSignIn.StyleController = this.layoutControl;
        this.btnSignIn.TabIndex = 2;
        this.btnSignIn.Text = "Giriş Yap";
        this.btnExit.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this.btnExit.Name = "btnExit";
        this.btnExit.StyleController = this.layoutControl;
        this.btnExit.TabIndex = 3;
        this.btnExit.Text = "Çıkış";
        this.errorProvider.ContainerControl = this;
        this.rootGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.rootGroup.GroupBordersVisible = false;
        this.rootGroup.Name = "rootGroup";
        this.rootGroup.TextVisible = false;
        this.rootGroup.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 50D });
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 50D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 84D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 32D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 32D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.rootGroup.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemTitle, this.itemUsername, this.itemPassword, this.itemError, this.itemSignIn, this.itemExit });
        this.itemTitle.Control = this.labelTitle;
        this.itemTitle.Name = "itemTitle";
        this.itemTitle.TextVisible = false;
        this.itemTitle.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemUsername.Control = this.txtUsername;
        this.itemUsername.Name = "itemUsername";
        this.itemUsername.Text = "Kullanıcı adı";
        this.itemUsername.OptionsTableLayoutItem.RowIndex = 1;
        this.itemUsername.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemPassword.Control = this.txtPassword;
        this.itemPassword.Name = "itemPassword";
        this.itemPassword.Text = "Parola";
        this.itemPassword.OptionsTableLayoutItem.RowIndex = 2;
        this.itemPassword.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemError.Control = this.labelError;
        this.itemError.Name = "itemError";
        this.itemError.TextVisible = false;
        this.itemError.OptionsTableLayoutItem.RowIndex = 3;
        this.itemError.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemSignIn.Control = this.btnSignIn;
        this.itemSignIn.Name = "itemSignIn";
        this.itemSignIn.TextVisible = false;
        this.itemSignIn.OptionsTableLayoutItem.RowIndex = 4;
        this.itemExit.Control = this.btnExit;
        this.itemExit.Name = "itemExit";
        this.itemExit.TextVisible = false;
        this.itemExit.OptionsTableLayoutItem.RowIndex = 4;
        this.itemExit.OptionsTableLayoutItem.ColumnIndex = 1;
        this.AcceptButton = this.btnSignIn;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.CancelButton = this.btnExit;
        this.ClientSize = new System.Drawing.Size(400, 284);
        this.Controls.Add(this.layoutControl);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "LoginForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "Clinora · Giriş";
        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        this.layoutControl.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.txtUsername.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.rootGroup)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTitle)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemUsername)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemPassword)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemError)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemSignIn)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemExit)).EndInit();
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutControl;
    private DevExpress.XtraEditors.LabelControl labelTitle;
    private DevExpress.XtraEditors.TextEdit txtUsername;
    private DevExpress.XtraEditors.ButtonEdit txtPassword;
    private DevExpress.XtraEditors.LabelControl labelError;
    private DevExpress.XtraEditors.SimpleButton btnSignIn;
    private DevExpress.XtraEditors.SimpleButton btnExit;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
    private DevExpress.XtraLayout.LayoutControlGroup rootGroup;
    private DevExpress.XtraLayout.LayoutControlItem itemTitle;
    private DevExpress.XtraLayout.LayoutControlItem itemUsername;
    private DevExpress.XtraLayout.LayoutControlItem itemPassword;
    private DevExpress.XtraLayout.LayoutControlItem itemError;
    private DevExpress.XtraLayout.LayoutControlItem itemSignIn;
    private DevExpress.XtraLayout.LayoutControlItem itemExit;
}
