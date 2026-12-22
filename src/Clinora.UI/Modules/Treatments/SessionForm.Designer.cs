namespace Clinora.UI.Modules.Treatments;

partial class SessionForm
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
        this.dateDay = new DevExpress.XtraEditors.DateEdit();
        this.itemDateDay = new DevExpress.XtraLayout.LayoutControlItem();
        this.timeStart = new DevExpress.XtraEditors.TimeEdit();
        this.itemTimeStart = new DevExpress.XtraLayout.LayoutControlItem();
        this.comboProcedure = new DevExpress.XtraEditors.ComboBoxEdit();
        this.itemComboProcedure = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnSave = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnSave = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnCancel = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnCancel = new DevExpress.XtraLayout.LayoutControlItem();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dateDay.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dateDay.Properties.CalendarTimeProperties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemDateDay)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.timeStart.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTimeStart)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.comboProcedure.Properties)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemComboProcedure)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.dateDay.Name = "dateDay";
        this.dateDay.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.dateDay);
        this.timeStart.Name = "timeStart";
        this.timeStart.Properties.DisplayFormat.FormatString = "HH:mm";
        this.timeStart.Properties.EditFormat.FormatString = "HH:mm";
        this.timeStart.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.timeStart);
        this.comboProcedure.Name = "comboProcedure";
        this.comboProcedure.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        this.comboProcedure.Properties.DropDownRows = 14;
        this.comboProcedure.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        this.comboProcedure.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.comboProcedure);
        this.btnSave.Name = "btnSave";
        this.btnSave.Text = "Planla";
        this.btnSave.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnSave);
        this.btnCancel.Name = "btnCancel";
        this.btnCancel.Text = "Vazgeç";
        this.btnCancel.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnCancel);
        this.itemDateDay.Control = this.dateDay;
        this.itemDateDay.Name = "itemDateDay";
        this.itemDateDay.Text = "Tarih";
        this.itemDateDay.OptionsTableLayoutItem.RowIndex = 0;
        this.itemDateDay.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemTimeStart.Control = this.timeStart;
        this.itemTimeStart.Name = "itemTimeStart";
        this.itemTimeStart.Text = "Saat";
        this.itemTimeStart.OptionsTableLayoutItem.RowIndex = 0;
        this.itemTimeStart.OptionsTableLayoutItem.ColumnIndex = 1;
        this.itemComboProcedure.Control = this.comboProcedure;
        this.itemComboProcedure.Name = "itemComboProcedure";
        this.itemComboProcedure.Text = "İşlem";
        this.itemComboProcedure.OptionsTableLayoutItem.RowIndex = 1;
        this.itemComboProcedure.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemComboProcedure.OptionsTableLayoutItem.ColumnSpan = 2;
        this.itemBtnSave.Control = this.btnSave;
        this.itemBtnSave.Name = "itemBtnSave";
        this.itemBtnSave.TextVisible = false;
        this.itemBtnSave.OptionsTableLayoutItem.RowIndex = 4;
        this.itemBtnSave.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnCancel.Control = this.btnCancel;
        this.itemBtnCancel.Name = "itemBtnCancel";
        this.itemBtnCancel.TextVisible = false;
        this.itemBtnCancel.OptionsTableLayoutItem.RowIndex = 4;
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
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemDateDay, this.itemTimeStart, this.itemComboProcedure, this.itemBtnSave, this.itemBtnCancel });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.errorProvider.ContainerControl = this;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(620, 165);
        this.Controls.Add(this.layoutMain);
        this.Name = "SessionForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Seans Planla";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dateDay.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dateDay.Properties.CalendarTimeProperties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemDateDay)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.timeStart.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemTimeStart)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.comboProcedure.Properties)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemComboProcedure)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.DateEdit dateDay;
    private DevExpress.XtraLayout.LayoutControlItem itemDateDay;
    private DevExpress.XtraEditors.TimeEdit timeStart;
    private DevExpress.XtraLayout.LayoutControlItem itemTimeStart;
    private DevExpress.XtraEditors.ComboBoxEdit comboProcedure;
    private DevExpress.XtraLayout.LayoutControlItem itemComboProcedure;
    private DevExpress.XtraEditors.SimpleButton btnSave;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnSave;
    private DevExpress.XtraEditors.SimpleButton btnCancel;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnCancel;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
}
