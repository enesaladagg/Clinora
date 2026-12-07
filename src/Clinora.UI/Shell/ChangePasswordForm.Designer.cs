namespace Clinora.UI.Shell;

partial class ChangePasswordForm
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
        this.txtCurrent = new DevExpress.XtraEditors.TextEdit();
        this.itemTxtCurrent = new DevExpress.XtraLayout.LayoutControlItem();
        this.txtPassword = new DevExpress.XtraEditors.TextEdit();
        this.itemTxtPassword = new DevExpress.XtraLayout.LayoutControlItem();
        this.txtRepeat = new DevExpress.XtraEditors.TextEdit();
        this.itemTxtRepeat = new DevExpress.XtraLayout.LayoutControlItem();
        this.labelRule = new DevExpress.XtraEditors.LabelControl();
        this.itemLabelRule = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnSave = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnSave = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnCancel = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnCancel = new DevExpress.XtraLayout.LayoutControlItem();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtCurrent.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtCurrent)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtPassword)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtRepeat.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtRepeat)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemLabelRule)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.txtCurrent.Name = "txtCurrent";
        this.txtCurrent.Properties.UseSystemPasswordChar = true;
        this.txtCurrent.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.txtCurrent);
        this.txtPassword.Name = "txtPassword";
        this.txtPassword.Properties.UseSystemPasswordChar = true;
        this.txtPassword.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.txtPassword);
        this.txtRepeat.Name = "txtRepeat";
        this.txtRepeat.Properties.UseSystemPasswordChar = true;
        this.txtRepeat.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.txtRepeat);
        this.labelRule.Name = "labelRule";
        this.labelRule.Text = "En az 8 karakter; en az bir harf ve bir rakam.";
        this.labelRule.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        this.labelRule.Appearance.Options.UseTextOptions = true;
        this.labelRule.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
        this.labelRule.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.labelRule);
        this.btnSave.Name = "btnSave";
        this.btnSave.Text = "Değiştir";
        this.btnSave.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnSave);
        this.btnCancel.Name = "btnCancel";
        this.btnCancel.Text = "Vazgeç";
        this.btnCancel.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnCancel);
        this.itemTxtCurrent.Control = this.txtCurrent;
        this.itemTxtCurrent.Name = "itemTxtCurrent";
        this.itemTxtCurrent.Text = "Mevcut parola";
        this.itemTxtCurrent.OptionsTableLayoutItem.RowIndex = 0;
        this.itemTxtCurrent.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTxtCurrent.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemTxtPassword.Control = this.txtPassword;
        this.itemTxtPassword.Name = "itemTxtPassword";
        this.itemTxtPassword.Text = "Yeni parola";
        this.itemTxtPassword.OptionsTableLayoutItem.RowIndex = 1;
        this.itemTxtPassword.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTxtPassword.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemTxtRepeat.Control = this.txtRepeat;
        this.itemTxtRepeat.Name = "itemTxtRepeat";
        this.itemTxtRepeat.Text = "Yeni parola (tekrar)";
        this.itemTxtRepeat.OptionsTableLayoutItem.RowIndex = 2;
        this.itemTxtRepeat.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTxtRepeat.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemLabelRule.Control = this.labelRule;
        this.itemLabelRule.Name = "itemLabelRule";
        this.itemLabelRule.TextVisible = false;
        this.itemLabelRule.OptionsTableLayoutItem.RowIndex = 3;
        this.itemLabelRule.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemLabelRule.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemBtnSave.Control = this.btnSave;
        this.itemBtnSave.Name = "itemBtnSave";
        this.itemBtnSave.TextVisible = false;
        this.itemBtnSave.OptionsTableLayoutItem.RowIndex = 5;
        this.itemBtnSave.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnCancel.Control = this.btnCancel;
        this.itemBtnCancel.Name = "itemBtnCancel";
        this.itemBtnCancel.TextVisible = false;
        this.itemBtnCancel.OptionsTableLayoutItem.RowIndex = 5;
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
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 30D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 24D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemTxtCurrent, this.itemTxtPassword, this.itemTxtRepeat, this.itemLabelRule, this.itemBtnSave, this.itemBtnCancel });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.errorProvider.ContainerControl = this;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(480, 240);
        this.Controls.Add(this.layoutMain);
        this.Name = "ChangePasswordForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Parola Değiştir";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtCurrent.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtCurrent)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtPassword.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtPassword)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.txtRepeat.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTxtRepeat)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemLabelRule)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.TextEdit txtCurrent;
    private DevExpress.XtraLayout.LayoutControlItem itemTxtCurrent;
    private DevExpress.XtraEditors.TextEdit txtPassword;
    private DevExpress.XtraLayout.LayoutControlItem itemTxtPassword;
    private DevExpress.XtraEditors.TextEdit txtRepeat;
    private DevExpress.XtraLayout.LayoutControlItem itemTxtRepeat;
    private DevExpress.XtraEditors.LabelControl labelRule;
    private DevExpress.XtraLayout.LayoutControlItem itemLabelRule;
    private DevExpress.XtraEditors.SimpleButton btnSave;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnSave;
    private DevExpress.XtraEditors.SimpleButton btnCancel;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnCancel;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
}
