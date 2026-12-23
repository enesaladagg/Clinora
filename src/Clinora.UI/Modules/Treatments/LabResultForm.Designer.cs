namespace Clinora.UI.Modules.Treatments;

partial class LabResultForm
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
        this.gridResults = new DevExpress.XtraGrid.GridControl();
        this.viewResults = new DevExpress.XtraGrid.Views.Grid.GridView();
        this.colResultsTestName = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colResultsValue = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colResultsUnit = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colResultsRange = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colResultsFlag = new DevExpress.XtraGrid.Columns.GridColumn();
        this.repoValue = new DevExpress.XtraEditors.Repository.RepositoryItemSpinEdit();
        this.itemGridResults = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnSave = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnSave = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnCancel = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnCancel = new DevExpress.XtraLayout.LayoutControlItem();
        this.errorProvider = new DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider(this.components);
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridResults)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.viewResults)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.repoValue)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridResults)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.gridResults.Name = "gridResults";
        this.gridResults.MainView = this.viewResults;
        this.gridResults.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { this.viewResults });
        this.gridResults.RepositoryItems.Add(this.repoValue);
        this.repoValue.Name = "repoValue";
        this.repoValue.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        this.repoValue.MaxValue = new decimal(new int[] { 99999, 0, 0, 0 });
        this.repoValue.Buttons.Clear();
        this.viewResults.GridControl = this.gridResults;
        this.viewResults.Name = "viewResults";
        this.viewResults.OptionsView.ShowGroupPanel = false;
        this.colResultsTestName.Caption = "Tetkik";
        this.colResultsTestName.FieldName = "TestName";
        this.colResultsTestName.Name = "colResultsTestName";
        this.colResultsTestName.Visible = true;
        this.colResultsTestName.VisibleIndex = 0;
        this.colResultsTestName.Width = 190;
        this.colResultsTestName.OptionsColumn.AllowEdit = false;
        this.colResultsTestName.OptionsColumn.AllowFocus = false;
        this.colResultsValue.Caption = "Sonuç";
        this.colResultsValue.FieldName = "Value";
        this.colResultsValue.Name = "colResultsValue";
        this.colResultsValue.Visible = true;
        this.colResultsValue.VisibleIndex = 1;
        this.colResultsValue.Width = 100;
        this.colResultsValue.ColumnEdit = this.repoValue;
        this.colResultsUnit.Caption = "Birim";
        this.colResultsUnit.FieldName = "Unit";
        this.colResultsUnit.Name = "colResultsUnit";
        this.colResultsUnit.Visible = true;
        this.colResultsUnit.VisibleIndex = 2;
        this.colResultsUnit.Width = 90;
        this.colResultsUnit.OptionsColumn.AllowEdit = false;
        this.colResultsUnit.OptionsColumn.AllowFocus = false;
        this.colResultsRange.Caption = "Referans";
        this.colResultsRange.FieldName = "Range";
        this.colResultsRange.Name = "colResultsRange";
        this.colResultsRange.Visible = true;
        this.colResultsRange.VisibleIndex = 3;
        this.colResultsRange.Width = 110;
        this.colResultsRange.OptionsColumn.AllowEdit = false;
        this.colResultsRange.OptionsColumn.AllowFocus = false;
        this.colResultsFlag.Caption = "Durum";
        this.colResultsFlag.FieldName = "Flag";
        this.colResultsFlag.Name = "colResultsFlag";
        this.colResultsFlag.Visible = true;
        this.colResultsFlag.VisibleIndex = 4;
        this.colResultsFlag.Width = 100;
        this.colResultsFlag.OptionsColumn.AllowEdit = false;
        this.colResultsFlag.OptionsColumn.AllowFocus = false;
        this.viewResults.Columns.AddRange(new DevExpress.XtraGrid.Columns.GridColumn[] { this.colResultsTestName, this.colResultsValue, this.colResultsUnit, this.colResultsRange, this.colResultsFlag });
        this.layoutMain.Controls.Add(this.gridResults);
        this.btnSave.Name = "btnSave";
        this.btnSave.Text = "Sonuçları Kaydet";
        this.btnSave.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnSave);
        this.btnCancel.Name = "btnCancel";
        this.btnCancel.Text = "Vazgeç";
        this.btnCancel.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnCancel);
        this.itemGridResults.Control = this.gridResults;
        this.itemGridResults.Name = "itemGridResults";
        this.itemGridResults.TextVisible = false;
        this.itemGridResults.OptionsTableLayoutItem.RowIndex = 0;
        this.itemGridResults.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemGridResults.OptionsTableLayoutItem.ColumnSpan = 3;
        this.itemBtnSave.Control = this.btnSave;
        this.itemBtnSave.Name = "itemBtnSave";
        this.itemBtnSave.TextVisible = false;
        this.itemBtnSave.OptionsTableLayoutItem.RowIndex = 1;
        this.itemBtnSave.OptionsTableLayoutItem.ColumnIndex = 1;
        this.itemBtnCancel.Control = this.btnCancel;
        this.itemBtnCancel.Name = "itemBtnCancel";
        this.itemBtnCancel.TextVisible = false;
        this.itemBtnCancel.OptionsTableLayoutItem.RowIndex = 1;
        this.itemBtnCancel.OptionsTableLayoutItem.ColumnIndex = 2;
        this.layoutMainRoot.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutMainRoot.GroupBordersVisible = false;
        this.layoutMainRoot.Name = "layoutMainRoot";
        this.layoutMainRoot.TextVisible = false;
        this.layoutMainRoot.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 36D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemGridResults, this.itemBtnSave, this.itemBtnCancel });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.errorProvider.ContainerControl = this;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.ClientSize = new System.Drawing.Size(640, 420);
        this.Controls.Add(this.layoutMain);
        this.Name = "LabResultForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Tetkik Sonuçları";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridResults)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.viewResults)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.repoValue)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridResults)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnSave)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnCancel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraGrid.GridControl gridResults;
    private DevExpress.XtraGrid.Views.Grid.GridView viewResults;
    private DevExpress.XtraGrid.Columns.GridColumn colResultsTestName;
    private DevExpress.XtraGrid.Columns.GridColumn colResultsValue;
    private DevExpress.XtraGrid.Columns.GridColumn colResultsUnit;
    private DevExpress.XtraGrid.Columns.GridColumn colResultsRange;
    private DevExpress.XtraGrid.Columns.GridColumn colResultsFlag;
    private DevExpress.XtraEditors.Repository.RepositoryItemSpinEdit repoValue;
    private DevExpress.XtraLayout.LayoutControlItem itemGridResults;
    private DevExpress.XtraEditors.SimpleButton btnSave;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnSave;
    private DevExpress.XtraEditors.SimpleButton btnCancel;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnCancel;
    private DevExpress.XtraEditors.DXErrorProvider.DXErrorProvider errorProvider;
}
