namespace Clinora.UI.Modules.Treatments;

partial class TreatmentListControl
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
        this.btnOpen = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnOpen = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnNewPlan = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnNewPlan = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnRefresh = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnRefresh = new DevExpress.XtraLayout.LayoutControlItem();
        this.gridControl = new DevExpress.XtraGrid.GridControl();
        this.viewControl = new DevExpress.XtraGrid.Views.Grid.GridView();
        this.colControlCreatedAt = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colControlPatientName = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colControlRecordType = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colControlDiagnosis = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colControlStatus = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colControlProgress = new DevExpress.XtraGrid.Columns.GridColumn();
        this.itemGridControl = new DevExpress.XtraLayout.LayoutControlItem();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnOpen)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnNewPlan)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnRefresh)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.viewControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridControl)).BeginInit();
        this.layoutMain.SuspendLayout();
        this.SuspendLayout();
        this.btnOpen.Name = "btnOpen";
        this.btnOpen.Text = "Aç";
        this.btnOpen.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnOpen);
        this.btnNewPlan.Name = "btnNewPlan";
        this.btnNewPlan.Text = "Yeni Tedavi Planı";
        this.btnNewPlan.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnNewPlan);
        this.btnRefresh.Name = "btnRefresh";
        this.btnRefresh.Text = "Yenile";
        this.btnRefresh.StyleController = this.layoutMain;
        this.layoutMain.Controls.Add(this.btnRefresh);
        this.gridControl.Name = "gridControl";
        this.gridControl.MainView = this.viewControl;
        this.gridControl.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { this.viewControl });
        this.viewControl.GridControl = this.gridControl;
        this.viewControl.Name = "viewControl";
        this.viewControl.OptionsView.ShowGroupPanel = false;
        this.viewControl.OptionsBehavior.Editable = false;
        this.colControlCreatedAt.Caption = "Tarih";
        this.colControlCreatedAt.FieldName = "CreatedAt";
        this.colControlCreatedAt.Name = "colControlCreatedAt";
        this.colControlCreatedAt.Visible = true;
        this.colControlCreatedAt.VisibleIndex = 0;
        this.colControlCreatedAt.Width = 110;
        this.colControlPatientName.Caption = "Hasta";
        this.colControlPatientName.FieldName = "PatientName";
        this.colControlPatientName.Name = "colControlPatientName";
        this.colControlPatientName.Visible = true;
        this.colControlPatientName.VisibleIndex = 1;
        this.colControlPatientName.Width = 180;
        this.colControlRecordType.Caption = "Kayıt Türü";
        this.colControlRecordType.FieldName = "RecordType";
        this.colControlRecordType.Name = "colControlRecordType";
        this.colControlRecordType.Visible = true;
        this.colControlRecordType.VisibleIndex = 2;
        this.colControlRecordType.Width = 150;
        this.colControlDiagnosis.Caption = "Tanı";
        this.colControlDiagnosis.FieldName = "Diagnosis";
        this.colControlDiagnosis.Name = "colControlDiagnosis";
        this.colControlDiagnosis.Visible = true;
        this.colControlDiagnosis.VisibleIndex = 3;
        this.colControlDiagnosis.Width = 200;
        this.colControlStatus.Caption = "Durum";
        this.colControlStatus.FieldName = "Status";
        this.colControlStatus.Name = "colControlStatus";
        this.colControlStatus.Visible = true;
        this.colControlStatus.VisibleIndex = 4;
        this.colControlStatus.Width = 100;
        this.colControlProgress.Caption = "İlerleme %";
        this.colControlProgress.FieldName = "Progress";
        this.colControlProgress.Name = "colControlProgress";
        this.colControlProgress.Visible = true;
        this.colControlProgress.VisibleIndex = 5;
        this.colControlProgress.Width = 80;
        this.viewControl.Columns.AddRange(new DevExpress.XtraGrid.Columns.GridColumn[] { this.colControlCreatedAt, this.colControlPatientName, this.colControlRecordType, this.colControlDiagnosis, this.colControlStatus, this.colControlProgress });
        this.layoutMain.Controls.Add(this.gridControl);
        this.itemBtnOpen.Control = this.btnOpen;
        this.itemBtnOpen.Name = "itemBtnOpen";
        this.itemBtnOpen.TextVisible = false;
        this.itemBtnOpen.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnOpen.OptionsTableLayoutItem.ColumnIndex = 1;
        this.itemBtnNewPlan.Control = this.btnNewPlan;
        this.itemBtnNewPlan.Name = "itemBtnNewPlan";
        this.itemBtnNewPlan.TextVisible = false;
        this.itemBtnNewPlan.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnNewPlan.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemBtnRefresh.Control = this.btnRefresh;
        this.itemBtnRefresh.Name = "itemBtnRefresh";
        this.itemBtnRefresh.TextVisible = false;
        this.itemBtnRefresh.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnRefresh.OptionsTableLayoutItem.ColumnIndex = 2;
        this.itemGridControl.Control = this.gridControl;
        this.itemGridControl.Name = "itemGridControl";
        this.itemGridControl.TextVisible = false;
        this.itemGridControl.OptionsTableLayoutItem.RowIndex = 1;
        this.itemGridControl.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemGridControl.OptionsTableLayoutItem.ColumnSpan = 4;
        this.layoutMainRoot.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.layoutMainRoot.GroupBordersVisible = false;
        this.layoutMainRoot.Name = "layoutMainRoot";
        this.layoutMainRoot.TextVisible = false;
        this.layoutMainRoot.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 172D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 90D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 104D });
        this.layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 100D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 34D });
        this.layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.layoutMainRoot.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemBtnOpen, this.itemBtnNewPlan, this.itemBtnRefresh, this.itemGridControl });
        this.layoutMain.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.Root = this.layoutMainRoot;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.Size = new System.Drawing.Size(1100, 640);
        this.Controls.Add(this.layoutMain);
        this.Name = "TreatmentListControl";
        ((System.ComponentModel.ISupportInitialize)(this.layoutMain)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.layoutMainRoot)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnOpen)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnNewPlan)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnRefresh)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.viewControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridControl)).EndInit();
        this.layoutMain.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutMain;
    private DevExpress.XtraLayout.LayoutControlGroup layoutMainRoot;
    private DevExpress.XtraEditors.SimpleButton btnOpen;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnOpen;
    private DevExpress.XtraEditors.SimpleButton btnNewPlan;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnNewPlan;
    private DevExpress.XtraEditors.SimpleButton btnRefresh;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnRefresh;
    private DevExpress.XtraGrid.GridControl gridControl;
    private DevExpress.XtraGrid.Views.Grid.GridView viewControl;
    private DevExpress.XtraGrid.Columns.GridColumn colControlCreatedAt;
    private DevExpress.XtraGrid.Columns.GridColumn colControlPatientName;
    private DevExpress.XtraGrid.Columns.GridColumn colControlRecordType;
    private DevExpress.XtraGrid.Columns.GridColumn colControlDiagnosis;
    private DevExpress.XtraGrid.Columns.GridColumn colControlStatus;
    private DevExpress.XtraGrid.Columns.GridColumn colControlProgress;
    private DevExpress.XtraLayout.LayoutControlItem itemGridControl;
}
