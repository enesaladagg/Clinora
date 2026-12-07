namespace Clinora.UI.Modules.Organization;

partial class StaffListControl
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
        this.gridControl = new DevExpress.XtraGrid.GridControl();
        this.gridView = new DevExpress.XtraGrid.Views.Grid.GridView();
        this.btnNew = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnNew = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnEdit = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnEdit = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnDelete = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnDelete = new DevExpress.XtraLayout.LayoutControlItem();
        this.btnRefresh = new DevExpress.XtraEditors.SimpleButton();
        this.itemBtnRefresh = new DevExpress.XtraLayout.LayoutControlItem();
        this.colgridViewFullName = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colgridViewRoleTitle = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colgridViewPhone = new DevExpress.XtraGrid.Columns.GridColumn();
        this.colgridViewHasAccount = new DevExpress.XtraGrid.Columns.GridColumn();
        this.itemGridControl = new DevExpress.XtraLayout.LayoutControlItem();
        this.rootGroup = new DevExpress.XtraLayout.LayoutControlGroup();
        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridView)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnNew)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnEdit)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnDelete)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnRefresh)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridControl)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.rootGroup)).BeginInit();
        this.layoutControl.SuspendLayout();
        this.SuspendLayout();
        this.btnNew.Name = "btnNew";
        this.btnNew.StyleController = this.layoutControl;
        this.btnNew.Text = "Yeni";
        this.layoutControl.Controls.Add(this.btnNew);
        this.itemBtnNew.Control = this.btnNew;
        this.itemBtnNew.Name = "itemBtnNew";
        this.itemBtnNew.TextVisible = false;
        this.itemBtnNew.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnNew.OptionsTableLayoutItem.ColumnIndex = 0;
        this.btnEdit.Name = "btnEdit";
        this.btnEdit.StyleController = this.layoutControl;
        this.btnEdit.Text = "Düzenle";
        this.layoutControl.Controls.Add(this.btnEdit);
        this.itemBtnEdit.Control = this.btnEdit;
        this.itemBtnEdit.Name = "itemBtnEdit";
        this.itemBtnEdit.TextVisible = false;
        this.itemBtnEdit.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnEdit.OptionsTableLayoutItem.ColumnIndex = 1;
        this.btnDelete.Name = "btnDelete";
        this.btnDelete.StyleController = this.layoutControl;
        this.btnDelete.Text = "Sil";
        this.layoutControl.Controls.Add(this.btnDelete);
        this.itemBtnDelete.Control = this.btnDelete;
        this.itemBtnDelete.Name = "itemBtnDelete";
        this.itemBtnDelete.TextVisible = false;
        this.itemBtnDelete.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnDelete.OptionsTableLayoutItem.ColumnIndex = 2;
        this.btnRefresh.Name = "btnRefresh";
        this.btnRefresh.StyleController = this.layoutControl;
        this.btnRefresh.Text = "Yenile";
        this.layoutControl.Controls.Add(this.btnRefresh);
        this.itemBtnRefresh.Control = this.btnRefresh;
        this.itemBtnRefresh.Name = "itemBtnRefresh";
        this.itemBtnRefresh.TextVisible = false;
        this.itemBtnRefresh.OptionsTableLayoutItem.RowIndex = 0;
        this.itemBtnRefresh.OptionsTableLayoutItem.ColumnIndex = 3;
        this.gridControl.MainView = this.gridView;
        this.gridControl.Name = "gridControl";
        this.gridControl.ViewCollection.AddRange(new DevExpress.XtraGrid.Views.Base.BaseView[] { this.gridView });
        this.gridView.GridControl = this.gridControl;
        this.gridView.Name = "gridView";
        this.gridView.OptionsView.ShowGroupPanel = false;
        this.gridView.OptionsBehavior.Editable = false;
        this.gridView.OptionsBehavior.ReadOnly = true;
        this.gridView.OptionsView.ShowAutoFilterRow = true;
        this.colgridViewFullName.Caption = "Ad Soyad";
        this.colgridViewFullName.FieldName = "FullName";
        this.colgridViewFullName.Name = "colgridViewFullName";
        this.colgridViewFullName.Visible = true;
        this.colgridViewFullName.VisibleIndex = 0;
        this.colgridViewFullName.Width = 240;
        this.colgridViewRoleTitle.Caption = "Görev";
        this.colgridViewRoleTitle.FieldName = "RoleTitle";
        this.colgridViewRoleTitle.Name = "colgridViewRoleTitle";
        this.colgridViewRoleTitle.Visible = true;
        this.colgridViewRoleTitle.VisibleIndex = 1;
        this.colgridViewRoleTitle.Width = 200;
        this.colgridViewPhone.Caption = "Telefon";
        this.colgridViewPhone.FieldName = "Phone";
        this.colgridViewPhone.Name = "colgridViewPhone";
        this.colgridViewPhone.Visible = true;
        this.colgridViewPhone.VisibleIndex = 2;
        this.colgridViewPhone.Width = 130;
        this.colgridViewHasAccount.Caption = "Giriş Hesabı";
        this.colgridViewHasAccount.FieldName = "HasAccount";
        this.colgridViewHasAccount.Name = "colgridViewHasAccount";
        this.colgridViewHasAccount.Visible = true;
        this.colgridViewHasAccount.VisibleIndex = 3;
        this.colgridViewHasAccount.Width = 90;
        this.gridView.Columns.AddRange(new DevExpress.XtraGrid.Columns.GridColumn[] { this.colgridViewFullName, this.colgridViewRoleTitle, this.colgridViewPhone, this.colgridViewHasAccount });
        this.layoutControl.Controls.Add(this.gridControl);
        this.itemGridControl.Control = this.gridControl;
        this.itemGridControl.Name = "itemGridControl";
        this.itemGridControl.TextVisible = false;
        this.itemGridControl.OptionsTableLayoutItem.RowIndex = 1;
        this.itemGridControl.OptionsTableLayoutItem.ColumnIndex = 0;
        this.itemGridControl.OptionsTableLayoutItem.ColumnSpan = 5;
        this.rootGroup.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        this.rootGroup.GroupBordersVisible = false;
        this.rootGroup.Name = "rootGroup";
        this.rootGroup.TextVisible = false;
        this.rootGroup.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Clear();
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Width = 130D });
        this.rootGroup.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Width = 100D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Absolute, Height = 34D });
        this.rootGroup.OptionsTableLayoutGroup.RowDefinitions.Add(new DevExpress.XtraLayout.RowDefinition() { SizeType = System.Windows.Forms.SizeType.Percent, Height = 100D });
        this.rootGroup.Items.AddRange(new DevExpress.XtraLayout.BaseLayoutItem[] { this.itemBtnNew, this.itemBtnEdit, this.itemBtnDelete, this.itemBtnRefresh, this.itemGridControl });
        this.layoutControl.Dock = System.Windows.Forms.DockStyle.Fill;
        this.layoutControl.Name = "layoutControl";
        this.layoutControl.Root = this.rootGroup;
        this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        this.Controls.Add(this.layoutControl);
        this.Name = "StaffListControl";
        this.Size = new System.Drawing.Size(1100, 640);
        ((System.ComponentModel.ISupportInitialize)(this.layoutControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.gridView)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnNew)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnEdit)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnDelete)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemBtnRefresh)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.itemGridControl)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.rootGroup)).EndInit();
        this.layoutControl.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private DevExpress.XtraLayout.LayoutControl layoutControl;
    private DevExpress.XtraGrid.GridControl gridControl;
    private DevExpress.XtraGrid.Views.Grid.GridView gridView;
    private DevExpress.XtraEditors.SimpleButton btnNew;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnNew;
    private DevExpress.XtraEditors.SimpleButton btnEdit;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnEdit;
    private DevExpress.XtraEditors.SimpleButton btnDelete;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnDelete;
    private DevExpress.XtraEditors.SimpleButton btnRefresh;
    private DevExpress.XtraLayout.LayoutControlItem itemBtnRefresh;
    private DevExpress.XtraGrid.Columns.GridColumn colgridViewFullName;
    private DevExpress.XtraGrid.Columns.GridColumn colgridViewRoleTitle;
    private DevExpress.XtraGrid.Columns.GridColumn colgridViewPhone;
    private DevExpress.XtraGrid.Columns.GridColumn colgridViewHasAccount;
    private DevExpress.XtraLayout.LayoutControlItem itemGridControl;
    private DevExpress.XtraLayout.LayoutControlGroup rootGroup;
}
