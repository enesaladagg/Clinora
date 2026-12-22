namespace Clinora.UI.Modules.Treatments;

partial class SessionResultForm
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
        this.spinPain = new DevExpress.XtraEditors.SpinEdit();
        this.itemSpinPain = new DevExpress.XtraLayout.LayoutControlItem();
        this.memoNotes = new DevExpress.XtraEditors.MemoEdit();
        this.itemMemoNotes = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnSave = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnSave = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnCancel = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnCancel = new DevExpress.XtraLayout.LayoutControlItem();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinPain.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemSpinPain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoNotes.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemMemoNotes)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.spinPain.Properties.IsFloatValue = false;
        this.spinPain.Properties.MaskSettings.Set("mask", "d");
        this.spinPain.Name = "spinPain";
        this.spinPain.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        this.spinPain.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.spinPain);
        this.memoNotes.Name = "memoNotes";
        this.memoNotes.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.memoNotes);
        this.btnSave.Name = "btnSave";
        this.btnSave.Text = "Kaydet";
        this.btnSave.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnSave);
        this.btnCancel.Name = "btnCancel";
        this.btnCancel.Text = "Vazgeç";
        this.btnCancel.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnCancel);
        this.itemSpinPain.Control = this.spinPain;
        this.itemSpinPain.Name = "itemSpinPain";
        this.itemSpinPain.Text = "Ağrı skoru (0-10)";
        this.itemSpinPain.OptionsTableLayoutItem.RowIndex = 0;
        this.itemSpinPain.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemMemoNotes.Control = this.memoNotes;
        this.itemMemoNotes.Name = "itemMemoNotes";
        this.itemMemoNotes.Text = "Not";
        this.itemMemoNotes.TextLocation = DevExpress.Utils.Locations.Top;
        this.itemMemoNotes.OptionsTableLayoutItem.RowIndex = 1;
        this.itemMemoNotes.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemMemoNotes.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemBtnSave.Control = this.btnSave;
        this.itemBtnSave.Name = "itemBtnSave";
        this.itemBtnSave.TextVisible = false;
        this.itemBtnSave.OptionsTableLayoutItem.RowIndex = 2;
        this.itemBtnSave.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnCancel.Control = this.btnCancel;
        this.itemBtnCancel.Name = "itemBtnCancel";
        this.itemBtnCancel.TextVisible = false;
        this.itemBtnCancel.OptionsTableLayoutItem.RowIndex = 2;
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
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemSpinPain, this.itemMemoNotes, this.itemBtnSave, this.itemBtnCancel });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.errorProvider.ContainerControl = this;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(520, 280);
        this.Controls.Add(this.layoutMain);
        this.Name = "SessionResultForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Seans Sonucu";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.spinPain.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemSpinPain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.memoNotes.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemMemoNotes)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.SpinEdit spinPain;
    private DevExpress.XtraLayout.LayoutControlItem itemSpinPain;
    private DevExpress.XtraEditors.MemoEdit memoNotes;
    private DevExpress.XtraLayout.LayoutControlItem itemMemoNotes;
    private DevExpress.XtraEditors.SimpleButton btnSave;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnSave;
    private DevExpress.XtraEditors.SimpleButton btnCancel;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnCancel;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
}
